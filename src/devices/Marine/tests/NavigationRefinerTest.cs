// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Iot.Device.Common;
using Iot.Device.Marine.Components;
using Iot.Device.Marine.Sentences;
using Iot.Device.Marine.Sentences.Nmea0183;
using Moq;
using UnitsNet;
using Xunit;

namespace Iot.Device.Marine.Tests
{
    public sealed class NavigationRefinerTest : IDisposable
    {
        private NavigationRefiner _autopilot;
        private List<NmeaSentence> _output;

        public NavigationRefinerTest()
        {
            _output = new List<NmeaSentence>();
            _autopilot = new NavigationRefiner(null, "NavigationRefiner", TalkerId.ElectronicChartDisplayAndInformationSystem, null);
            _autopilot.OnNewSequence += (source, sentence) => _output.Add(sentence);
        }

        public void Dispose()
        {
            _autopilot.Dispose();
        }

        [Fact]
        public void DoesNothingWhenNoUsableInput()
        {
            _autopilot.CalculateNewStatus(0, DateTimeOffset.UtcNow);
        }

        [Fact]
        public void StatusAfterCtor()
        {
            Assert.False(_autopilot.Running);
            Assert.Null(_autopilot.NextWaypoint);
            Assert.Equal(AutopilotErrorState.Unknown, _autopilot.OperationState);
        }

        [Fact]
        public void StartAndStopThread()
        {
            _autopilot.StartDecode();
            Assert.True(_autopilot.Running);
            _autopilot.StopDecode();
            Assert.False(_autopilot.Running);
        }

        [Fact]
        public void CalculationLoopWithExternalInput()
        {
            string[] inputSequences =
            {
                // Messages in a typical scenario, where an external GPS sends a route and navigates along it
                "$GPWPL,4729.0235,N,00929.0536,E,R1",
                "$GPWPL,4729.1845,N,00929.7746,E,R2",
                "$GPWPL,4729.1214,N,00930.2754,E,R3",
                "$GPWPL,4728.9218,N,00930.3359,E,R4",
                "$GPWPL,4728.8150,N,00929.9999,E,R5",
                "$GPBOD,244.8,T,242.9,M,R5,R4",
                "$GPRMB,A,0.50,L,R4,R5,4728.8150,N,00929.9999,E,0.737,201.6,-1.7,V,D",
                "$GPRMC,115615.000,A,4729.49810,N,00930.39910,E,1.600,38.500,240520,1.900,E,D",
                "$GPRTE,1,1,c,Route 008,R1,R2,R3,R4,R5",
                "$HCHDG,30.9,,,1.9,E",
                "$GPXTE,A,A,0.500,L,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A"
            };

            // Similar to input, except with added accuracy and some additional messages
            // (even though quite a bit of the information is redundant across messages)
            string[] expectedOutput =
            {
                "$GPRMB,A,0.504,L,R4,R5,4728.81500,N,00929.99990,E,0.735,201.6,-1.5,V,D",
                "$GPXTE,A,A,0.504,L,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A",
                "$GPBWC,183758.833,4728.81500,N,00929.99990,E,201.6,T,199.7,M,0.735,N,R5,D",
                "$GPBOD,244.9,T,243.0,M,R5,R4",
                "$GPWPL,4729.02350,N,00929.05360,E,R1",
                "$GPWPL,4729.18450,N,00929.77460,E,R2",
                "$GPWPL,4729.12140,N,00930.27540,E,R3",
                "$GPWPL,4728.92180,N,00930.33590,E,R4",
                "$GPWPL,4728.81500,N,00929.99990,E,R5",
                "$GPRTE,2,1,c,Route 008,R1,R2,R3",
                "$GPRTE,2,2,c,Route 008,R4,R5"
            };

            DateTimeOffset now = new DateTimeOffset(2020, 05, 31, 18, 37, 58, 833, TimeSpan.Zero);
            _autopilot.SentenceCache.MaxDataAge = Timeout.InfiniteTimeSpan;
            ParseSequencesAndAddToCache(inputSequences);
            _autopilot.CalculateNewStatus(0, now);

            for (int i = 0; i < expectedOutput.Length; i++)
            {
                string txt = _output[i].ToNmeaParameterList();
                Assert.StartsWith("$EC", _output[i].ToNmeaMessage());
                // Recombine message to make comparison easier
                txt = $"${TalkerId.GlobalPositioningSystem}{_output[i].SentenceId},{txt}";
                Assert.Equal(expectedOutput[i], txt);
            }
        }

        [Fact]
        public void CalculationLoopWithExternalInputRmbOnly()
        {
            _autopilot.SentenceCache.MaxDataAge = Timeout.InfiniteTimeSpan;
            string[] inputSequences =
            {
                // Messages in a typical scenario, where an external GPS sends just an RMB, but no waypoints
                "$GPBOD,244.8,T,242.9,M,R5,R4",
                "$GPRMB,A,0.50,L,R4,R5,4728.8150,N,00929.9999,E,0.737,201.6,-1.7,V,D",
                "$GPRMC,115615.000,A,4729.49810,N,00930.39910,E,1.600,38.500,240520,1.900,E,D",
                "$HCHDG,30.9,,,1.9,E",
                "$GPXTE,A,A,0.500,L,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A"
            };

            // Similar to input, except with added accuracy and some additional messages
            // (even though quite a bit of the information is redundant across messages)
            string[] expectedOutput =
            {
                // This becomes the origin, so cross track error is 0
                "$GPRMB,A,0.000,R,Origin,R5,4728.81500,N,00929.99990,E,0.735,201.6,-1.5,V,D",
                "$GPXTE,A,A,0.000,R,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A",
                "$GPBWC,183758.833,4728.81500,N,00929.99990,E,201.6,T,199.7,M,0.735,N,R5,D",
                "$GPBOD,201.6,T,199.7,M,R5,Origin",
                "$GPWPL,4729.49810,N,00930.39910,E,Origin",
                "$GPWPL,4728.81500,N,00929.99990,E,R5",
                "$GPRTE,1,1,c,Goto,Origin,R5"
            };

            DateTimeOffset now = new DateTimeOffset(2020, 05, 31, 18, 37, 58, 833, TimeSpan.Zero);

            ParseSequencesAndAddToCache(inputSequences);
            _autopilot.CalculateNewStatus(0, now);
            for (int i = 0; i < expectedOutput.Length; i++)
            {
                string txt = _output[i].ToNmeaParameterList();
                txt = $"${TalkerId.GlobalPositioningSystem}{_output[i].SentenceId},{txt}";
                Assert.Equal(expectedOutput[i], txt);
            }
        }

        [Fact]
        public void CalculationLoopWithExternalInputRmbOnlyReconstructLastWp()
        {
            _autopilot.SentenceCache.MaxDataAge = Timeout.InfiniteTimeSpan; // because the data is in the past
            string[] inputSequences =
            {
                // Messages in a typical scenario, where an external GPS sends just an RMB, but no waypoints
                "$GPBOD,244.8,T,242.9,M,R4,",
                "$GPRMB,A,0.50,L,,R4,4728.8150,N,00929.9999,E,0.737,201.6,-1.7,V,D",
                "$GPRMC,115615.000,A,4729.49810,N,00930.39910,E,1.600,38.500,240520,1.900,E,D",
                "$HCHDG,30.9,,,1.9,E",
                "$GPXTE,A,A,0.500,L,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A"
            };

            string[] inputSequences2 =
            {
                // Message set after switching legs
                "$GPBOD,244.8,T,242.9,M,R5,",
                "$GPRMB,A,0.50,L,Origin,R5,4728.8250,N,00930.2000,E,0.737,201.6,-1.7,V,D",
                "$GPRMC,115615.000,A,4730.49810,N,00930.39910,E,1.600,38.500,240520,1.900,E,D",
                "$HCHDG,30.9,,,1.9,E",
                "$GPXTE,A,A,0.400,L,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A"
            };

            // Similar to input, except with added accuracy and some additional messages
            // (even though quite a bit of the information is redundant across messages)
            string[] expectedOutput =
            {
                // This becomes the origin, so cross track error is 0
                "$GPRMB,A,0.000,R,Origin,R4,4728.81500,N,00929.99990,E,0.735,201.6,-1.5,V,D",
                "$GPXTE,A,A,0.000,R,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A",
                "$GPBWC,183758.833,4728.81500,N,00929.99990,E,201.6,T,199.7,M,0.735,N,R4,D",
                "$GPBOD,201.6,T,199.7,M,R4,Origin",
                "$GPWPL,4729.49810,N,00930.39910,E,Origin",
                "$GPWPL,4728.81500,N,00929.99990,E,R4",
                "$GPRTE,1,1,c,Goto,Origin,R4"
            };

            string[] expectedOutput2 =
            {
                // This becomes the origin, so cross track error is 0
                "$GPRMB,A,0.000,R,Origin,R5,4728.82500,N,00930.20000,E,1.679,184.6,-1.3,V,D",
                "$GPXTE,A,A,0.000,R,N,D",
                "$GPVTG,38.5,T,36.6,M,1.6,N,3.0,K,A",
                "$GPBWC,183759.833,4728.82500,N,00930.20000,E,184.6,T,182.7,M,1.679,N,R5,D",
                "$GPBOD,184.6,T,182.7,M,R5,Origin",
                "$GPWPL,4730.49810,N,00930.39910,E,Origin",
                "$GPWPL,4728.82500,N,00930.20000,E,R5",
                "$GPRTE,1,1,c,Goto,Origin,R5"
            };

            var expectedHere = expectedOutput;
            DateTimeOffset now = new DateTimeOffset(2020, 05, 31, 18, 37, 58, 833, TimeSpan.Zero);

            ParseSequencesAndAddToCache(inputSequences);
            _autopilot.CalculateNewStatus(0, now);
            Assert.Equal(AutopilotErrorState.DirectGoto, _autopilot.OperationState);
            Assert.Equal("Origin", _autopilot.PreviousWaypoint?.WaypointName);
            Assert.Equal("R4", _autopilot.NextWaypoint?.WaypointName);
            for (int i = 0; i < expectedHere.Length; i++)
            {
                string txt = _output[i].ToNmeaParameterList();
                txt = $"${TalkerId.GlobalPositioningSystem}{_output[i].SentenceId},{txt}";
                Assert.Equal(expectedHere[i], txt);
            }

            _output.Clear();

            expectedHere = expectedOutput2;
            ParseSequencesAndAddToCache(inputSequences2);
            _autopilot.CalculateNewStatus(2, now + TimeSpan.FromSeconds(1));
            Assert.Equal(AutopilotErrorState.DirectGoto, _autopilot.OperationState);
            Assert.Equal("Origin", _autopilot.PreviousWaypoint?.WaypointName);
            Assert.Equal("R5", _autopilot.NextWaypoint?.WaypointName);
            for (int i = 0; i < expectedHere.Length; i++)
            {
                string txt = _output[i].ToNmeaParameterList();
                txt = $"${TalkerId.GlobalPositioningSystem}{_output[i].SentenceId},{txt}";
                Assert.Equal(expectedHere[i], txt);
            }
        }

        private void ParseSequencesAndAddToCache(IEnumerable<string> inputSequences)
        {
            DateTimeOffset now = DateTimeOffset.Now;
            foreach (var seq in inputSequences)
            {
                var decoded = TalkerSentence.FromSentenceString(seq, out var error)!;
                Assert.Equal(NmeaError.None, error);
                Assert.NotNull(decoded);
                var s = decoded.TryGetTypedValue(ref now)!;
                _autopilot.SendSentence(new LoggingSink("Unused", null), s);
            }
        }

        [Fact]
        public void FullAutoRouting()
        {
            var testRoute = new List<RoutePoint>();
            testRoute.Add(new RoutePoint("R1", 0, 3, "A1", new GeographicPosition(1, 0, 0), Angle.Zero, Length.Zero));
            testRoute.Add(new RoutePoint("R1", 1, 3, "A2", new GeographicPosition(1.001, 0, 0), Angle.FromDegrees(10), Length.Zero));
            testRoute.Add(new RoutePoint("R1", 2, 3, "A3", new GeographicPosition(1.002, 0.001, 0), Angle.Zero, Length.Zero));
            Route rt = new Route("TEST", testRoute);
            _autopilot.ActivateRoute(rt);
            SetPositionAndTrack(new GeographicPosition(0.9, 0, 0), Angle.Zero);

            _autopilot.CalculateNewStatus(0, DateTimeOffset.UtcNow);
            Assert.Equal(AutopilotErrorState.OperatingAsMaster, _autopilot.OperationState);
            Assert.Equal(testRoute[0], _autopilot.NextWaypoint);
            Assert.Equal(9, _output.Count);

            SetPositionAndTrack(new GeographicPosition(0.9001, 0.001, 0), Angle.FromDegrees(5));
            _autopilot.CalculateNewStatus(1, DateTimeOffset.UtcNow);

            Assert.Equal(AutopilotErrorState.OperatingAsMaster, _autopilot.OperationState);
            Assert.Equal(testRoute[0], _autopilot.NextWaypoint);
            Assert.Equal(14, _output.Count);

            // Run over first waypoint (on the left of the track)
            SetPositionAndTrack(new GeographicPosition(1.0005, -0.001, 0), Angle.FromDegrees(5));
            _autopilot.CalculateNewStatus(2, DateTimeOffset.UtcNow);

            Assert.Equal(AutopilotErrorState.OperatingAsMaster, _autopilot.OperationState);
            Assert.Equal(testRoute[1], _autopilot.NextWaypoint);
            Assert.Equal(23, _output.Count);
            Assert.Contains(_output, x => x.SentenceId == RoutePart.Id);
        }

        private void SetPositionAndTrack(GeographicPosition position, Angle track)
        {
            _autopilot.SendSentence(new LoggingSink("Test", null), new RecommendedMinimumNavigationInformation(DateTimeOffset.Now,
                position, Speed.FromMetersPerSecond(10), track, Angle.FromDegrees(-2)));
        }
    }
}
