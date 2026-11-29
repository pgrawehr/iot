// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;

namespace Iot.Device.Marine
{
    /// <summary>
    /// The parser factory for NMEA 0183. This is the default factory for this library.
    /// </summary>
    public sealed class Nmea0183ParserFactory : INmeaParserFactory
    {
        /// <inheritdoc/>
        public NmeaParser CreateParser(string interfaceName, Stream source, Stream? sink)
        {
            return new Nmea0183Parser(interfaceName, source, sink);
        }
    }
}
