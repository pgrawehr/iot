// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Original code taken from https://github.com/yellowfeather/AisParser, under MIT License

using Iot.Device.Marine.Ais;

namespace Iot.Device.Marine.Sentences.AisSentences
{
    internal record PositionReportClassAResponseToInterrogationMessage : PositionReportClassAMessageBase
    {
        public PositionReportClassAResponseToInterrogationMessage()
            : base(AisMessageType.PositionReportClassAResponseToInterrogation)
        {
        }

        public PositionReportClassAResponseToInterrogationMessage(Payload payload)
            : base(AisMessageType.PositionReportClassAResponseToInterrogation, payload)
        {
        }
    }
}
