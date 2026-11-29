// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Original code taken from https://github.com/yellowfeather/AisParser, under MIT License

using Iot.Device.Marine.Ais;

namespace Iot.Device.Marine.Sentences.AisSentences
{
    internal record PositionReportClassAMessage : PositionReportClassAMessageBase
    {
        public PositionReportClassAMessage()
            : base(AisMessageType.PositionReportClassA)
        {
        }

        public PositionReportClassAMessage(Payload payload)
            : base(AisMessageType.PositionReportClassA, payload)
        {
        }
    }
}
