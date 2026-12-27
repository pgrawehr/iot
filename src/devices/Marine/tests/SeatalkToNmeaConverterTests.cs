// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Iot.Device.Marine.Components;
using Iot.Device.Marine.Sentences.Nmea2000;
using Moq;
using Xunit;

namespace Iot.Device.Marine.Tests
{
    public class SeatalkToNmeaConverterTests
    {
        private readonly SeatalkToNmeaConverter _converter;
        private readonly AutoPilotRemoteController _autoPilotRemoteController;
        private readonly TestSource _dummyInterface;

        public SeatalkToNmeaConverterTests()
        {
            _dummyInterface = new TestSource();
            _autoPilotRemoteController = new AutoPilotRemoteController("AutopilotRemoteController", _dummyInterface.InterfaceName);
            _converter = new SeatalkToNmeaConverter("TestInterface", _dummyInterface.InterfaceName, _autoPilotRemoteController);
        }

        [Fact]
        public void CanStartAndStop()
        {
            _autoPilotRemoteController.StartDecode();
            _converter.StartDecode();
            _converter.SendSentence(_dummyInterface, new BinarySwitchStatus(0)); // Doesn't do anything, just to make sure the converter is running and can handle messages
            _converter.StopDecode();
            _autoPilotRemoteController.StopDecode();
        }
    }
}
