using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.BrowserMessages;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.Nvan;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.xplane;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.Tests.Nvan
{
    [TestClass]
    public class NvanPrefetchTests
    {
        private Mock<NvanCacheInterface> _mockNvanCache;
        private ExecutionManager _executionManager;
        private List<string> _prefetched;

        [TestInitialize]
        public void Setup()
        {
            MessageExchange.Instance.SetPublisher(new Mock<IMessagePublisher>().Object);
            _prefetched = null;
            _mockNvanCache = new Mock<NvanCacheInterface>();
            _mockNvanCache
                .Setup(c => c.Prefetch(It.IsAny<IEnumerable<string>>()))
                .Callback<IEnumerable<string>>(paths => _prefetched = paths.ToList());

            _executionManager = new ExecutionManager(
                IntPtr.Zero,
                new Mock<XplaneCacheInterface>().Object,
                new Mock<SimConnectCacheInterface>().Object,
                new Mock<FSUIPCCacheInterface>().Object,
                new Mock<ProSimCacheInterface>().Object,
                _mockNvanCache.Object);
        }

        private static ButtonInputConfig Button(InputAction onPress, InputAction onRelease = null)
        {
            return new ButtonInputConfig { onPress = onPress, onRelease = onRelease };
        }

        private static Project ProjectWith(params IConfigItem[] items)
        {
            var configFile = new ConfigFile();
            configFile.ConfigItems.AddRange(items);
            var project = new Project();
            project.ConfigFiles.Add(configFile);
            return project;
        }

        #region GetNvanInputActions

        [TestMethod]
        public void GetNvanInputActions_ShouldReturnActionsOfInputAndOutputConfigs_WhenProjectHasBoth()
        {
            // Arrange
            var items = new List<IConfigItem>
            {
                new InputConfigItem
                {
                    button = Button(
                        new NvanInputAction { Path = "overhead.elec.bat1.pressed", Expression = "1-$" },
                        new VariableInputAction())
                },
                new OutputConfigItem
                {
                    ButtonInputConfig = Button(new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" })
                }
            };

            // Act
            var paths = ExecutionManager.GetNvanInputActions(items).Select(a => a.Path).ToList();

            // Assert
            Assert.HasCount(2, paths);
            Assert.Contains("overhead.elec.bat1.pressed", paths);
            Assert.Contains("glare.fcu.ap1.pressed", paths);
        }

        #endregion

        #region PrefetchNvanInputValues

        [TestMethod]
        public void PrefetchNvanInputValues_ShouldPrefetchOnlyRelativeActions_WhenConnected()
        {
            // Arrange
            _mockNvanCache.Setup(c => c.IsConnected()).Returns(true);
            _executionManager.Project = ProjectWith(
                new InputConfigItem { button = Button(new NvanInputAction { Path = "overhead.elec.bat1.pressed", Expression = "1-$" }) },
                new InputConfigItem { button = Button(new NvanInputAction { Path = "glare.fcu.hdgKnob", Expression = "$+1" }) },
                new InputConfigItem
                {
                    button = Button(
                        new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "1" },
                        new NvanInputAction { Path = "glare.fcu.ap1.pressed", Expression = "0" })
                });

            // Act
            _executionManager.PrefetchNvanInputValues();

            // Assert
            Assert.IsNotNull(_prefetched);
            Assert.HasCount(2, _prefetched);
            Assert.Contains("overhead.elec.bat1.pressed", _prefetched);
            Assert.Contains("glare.fcu.hdgKnob", _prefetched);
        }

        [TestMethod]
        public void PrefetchNvanInputValues_ShouldDoNothing_WhenNotConnected()
        {
            // Arrange
            _mockNvanCache.Setup(c => c.IsConnected()).Returns(false);
            _executionManager.Project = ProjectWith(
                new InputConfigItem { button = Button(new NvanInputAction { Path = "overhead.elec.bat1.pressed", Expression = "1-$" }) });

            // Act
            _executionManager.PrefetchNvanInputValues();

            // Assert
            _mockNvanCache.Verify(c => c.Prefetch(It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        #endregion

        #region NvanCache.Prefetch

        [TestMethod]
        public void Prefetch_ShouldNotThrow_WhenNotConnected()
        {
            // Arrange
            var cache = new NvanCache();

            // Act
            cache.Prefetch(["overhead.elec.bat1.pressed"]);

            // Assert
            Assert.IsFalse(cache.IsConnected());
        }

        #endregion
    }
}
