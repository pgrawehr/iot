// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Iot.Device.Common;

namespace Iot.Device.Marine.Sentences.Nmea0183
{
    /// <summary>
    /// GLL message: Current position, fast update. Contains a subset of the GGA message, but is intended to be transmitted more often.
    /// Message size was important when NMEA was first designed, since it uses only 4800 Baud by default
    /// </summary>
    public class PositionFastUpdate : Nmea0183Sentence
    {
        /// <summary>
        /// The sentence ID GLL
        /// </summary>
        public static SentenceId Id => new SentenceId("GLL");
        private static bool Matches(SentenceId sentence) => Id == sentence;
        private static bool Matches(TalkerSentence sentence) => Matches(sentence.Id);

        /// <summary>
        /// GPS Status
        /// </summary>
        public GpsQuality Status { get; private set; }

        /// <summary>
        /// Position
        /// </summary>
        public GeographicPosition Position
        {
            get;
        }

        /// <summary>
        /// Number of digits to use to print the position in the NMEA0183 message
        /// </summary>
        public int PositionDigits
        {
            get;
            set;
        }

        /// <summary>
        /// See <see cref="NmeaSentence"/> for constructor usage
        /// </summary>
        /// <param name="sentence">A sentence to deconstruct</param>
        /// <param name="time">The current time</param>
        /// <exception cref="ArgumentException">This is not the correct sentence type</exception>
        public PositionFastUpdate(TalkerSentence sentence, DateTimeOffset time)
            : this(sentence.TalkerId, Matches(sentence) ? sentence.Fields : throw new ArgumentException($"SentenceId does not match expected id '{Id}'"), time)
        {
        }

        /// <summary>
        /// See <see cref="NmeaSentence"/> for constructor usage
        /// </summary>
        public PositionFastUpdate(TalkerId talkerId, IEnumerable<string> fields, DateTimeOffset time)
            : base(talkerId, Id, time)
        {
            IEnumerator<string> field = fields.GetEnumerator();
            PositionDigits = 5;

            double? lat = ReadValue(field);
            CardinalDirection? latTurn = (CardinalDirection?)ReadChar(field);
            double? lon = ReadValue(field);
            CardinalDirection? lonTurn = (CardinalDirection?)ReadChar(field);

            string timeString = ReadString(field);

            string gpsStatus = ReadString(field);

            DateTimeOffset dateTime;
            dateTime = ParseDateTime(time, timeString);

            DateTime = dateTime;
            if (gpsStatus == "A")
            {
                if (lat != null && lon != null)
                {
                    Valid = true;
                    double latitudeDegrees = RecommendedMinimumNavigationInformation.Nmea0183ToDegrees(lat, latTurn).GetValueOrDefault(0);
                    double longitudeDegrees = RecommendedMinimumNavigationInformation.Nmea0183ToDegrees(lon, lonTurn).GetValueOrDefault(0);
                    Position = new GeographicPosition(latitudeDegrees, longitudeDegrees, 0);
                }
                else
                {
                    // No improvement over RMC if these are not all valid
                    Position = new GeographicPosition();
                    Valid = false;
                }
            }
            else
            {
                Position = new GeographicPosition();
                Valid = false;
            }
        }

        /// <summary>
        /// See <see cref="NmeaSentence"/> for constructor usage
        /// </summary>
        public PositionFastUpdate(DateTimeOffset dateTime, GeographicPosition position)
        : base(OwnTalkerId, Id, dateTime)
        {
            position = position.NormalizeLongitudeTo180Degrees();
            Position = position;
            PositionDigits = 5;
            Valid = true;
        }

        /// <summary>
        /// This is true for this message type
        /// </summary>
        public override bool ReplacesOlderInstance => true;

        /// <inheritdoc />
        public override string ToNmeaParameterList()
        {
            StringBuilder b = new StringBuilder();
            RecommendedMinimumNavigationInformation.DegreesToNmea0183(Position.Latitude, true, PositionDigits, b);
            RecommendedMinimumNavigationInformation.DegreesToNmea0183(Position.Longitude, false, PositionDigits, b);
            string time = Valid ? DateTime.ToString("HHmmss.fff", CultureInfo.InvariantCulture) : string.Empty;
            b.Append(time);
            b.Append(",A,D");
            return b.ToString();
        }

        /// <inheritdoc />
        public override string ToReadableContent()
        {
            if (Position.ContainsValidPosition())
            {
                return $"Position: {Position}";
            }

            return "Position unknown";
        }
    }
}
