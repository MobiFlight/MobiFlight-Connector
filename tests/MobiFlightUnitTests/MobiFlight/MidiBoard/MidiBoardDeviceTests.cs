namespace MobiFlight
{
    [TestClass()]
    public class MidiBoardDeviceTests
    {
        [TestMethod()]
        public void MidiBoardOutputDevice_HasCorrectType()
        {
            // Arrange

            // Act
            var outputDevice = new MidiBoardOutputDevice();
            
            // Assert
            Assert.AreEqual(DeviceType.Output, outputDevice.Type);
        }
    }
}
