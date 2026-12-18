using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Controllers;
using System;
using System.Collections.Generic;

namespace MobiFlightUnitTests.Controllers
{
    [TestClass]
    public class ControllerSettingsStoreTests
    {
        private string persistedJson;

        private ControllerSettingsStore CreateStore(string initialJson = "{}")
        {
            persistedJson = initialJson;
            return new ControllerSettingsStore(() => persistedJson, json => persistedJson = json);
        }

        #region RegisterDetectedController

        [TestMethod]
        public void RegisterDetectedController_ShouldEnableAndRecordController_WhenSeenForTheFirstTime()
        {
            // Arrange
            var store = CreateStore();

            // Act
            var isEnabled = store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, []);

            // Assert
            Assert.IsTrue(isEnabled);
            var entry = store.GetAll()["JS-1"];
            Assert.AreEqual("Alpha Flight Controls", entry.Name);
            Assert.AreEqual(ControllerType.Joystick, entry.Type);
            Assert.IsTrue(entry.Enabled);
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldDisableController_WhenNameIsInLegacyExclusionList()
        {
            // Arrange
            var store = CreateStore();

            // Act
            var isEnabled = store.RegisterDetectedController("MI-1", "X-TOUCH MINI", ControllerType.Midi, ["X-TOUCH MINI"]);

            // Assert
            Assert.IsFalse(isEnabled);
            Assert.IsFalse(store.GetAll()["MI-1"].Enabled);
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldDisableEveryControllerWithThatName_WhenNameIsInLegacyExclusionList()
        {
            // Arrange
            var store = CreateStore();
            List<string> legacyExcludedNames = ["BU0836 Interface"];

            // Act
            var firstIsEnabled = store.RegisterDetectedController("JS-1", "BU0836 Interface", ControllerType.Joystick, legacyExcludedNames);
            var secondIsEnabled = store.RegisterDetectedController("JS-2", "BU0836 Interface", ControllerType.Joystick, legacyExcludedNames);

            // Assert
            Assert.IsFalse(firstIsEnabled);
            Assert.IsFalse(secondIsEnabled);
            Assert.HasCount(2, store.GetAll());
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldIgnoreLegacyExclusionList_WhenControllerIsAlreadyKnown()
        {
            // Arrange
            var store = CreateStore();
            store.RegisterDetectedController("JS-1", "BU0836 Interface", ControllerType.Joystick, ["BU0836 Interface"]);
            store.SetEnabled("JS-1", true);

            // Act
            var isEnabled = store.RegisterDetectedController("JS-1", "BU0836 Interface", ControllerType.Joystick, ["BU0836 Interface"]);

            // Assert
            Assert.IsTrue(isEnabled);
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldTreatIdenticalControllersSeparately_WhenOnlyOneIsDisabled()
        {
            // Arrange
            var store = CreateStore();
            store.RegisterDetectedController("JS-1", "BU0836 Interface", ControllerType.Joystick, []);
            store.RegisterDetectedController("JS-2", "BU0836 Interface", ControllerType.Joystick, []);
            store.SetEnabled("JS-2", false);

            // Act
            var firstIsEnabled = store.RegisterDetectedController("JS-1", "BU0836 Interface", ControllerType.Joystick, []);
            var secondIsEnabled = store.RegisterDetectedController("JS-2", "BU0836 Interface", ControllerType.Joystick, []);

            // Assert
            Assert.IsTrue(firstIsEnabled);
            Assert.IsFalse(secondIsEnabled);
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldUpdateLastKnownName_WhenNameChanged()
        {
            // Arrange
            var store = CreateStore();
            store.RegisterDetectedController("JS-1", "Old Name", ControllerType.Joystick, []);

            // Act
            store.RegisterDetectedController("JS-1", "New Name", ControllerType.Joystick, []);

            // Assert
            Assert.AreEqual("New Name", store.GetAll()["JS-1"].Name);
        }

        [TestMethod]
        public void RegisterDetectedController_ShouldEnableController_WhenLegacyExclusionListIsNull()
        {
            // Arrange
            var store = CreateStore();

            // Act
            var isEnabled = store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, null);

            // Assert
            Assert.IsTrue(isEnabled);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void RegisterDetectedController_ShouldThrow_WhenSerialIsMissing(string serial)
        {
            // Arrange
            var store = CreateStore();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                store.RegisterDetectedController(serial, "Alpha Flight Controls", ControllerType.Joystick, []),
                "An empty serial must be rejected.");
        }

        #endregion

        #region SetEnabled

        [TestMethod]
        public void SetEnabled_ShouldPersistState_WhenControllerIsKnown()
        {
            // Arrange
            var store = CreateStore();
            store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, []);

            // Act
            var result = store.SetEnabled("JS-1", false);

            // Assert
            Assert.IsTrue(result);
            var reloadedStore = new ControllerSettingsStore(() => persistedJson, _ => { });
            Assert.IsFalse(reloadedStore.GetAll()["JS-1"].Enabled);
        }

        [TestMethod]
        [DataRow("JS-unknown")]
        [DataRow("")]
        [DataRow(null)]
        public void SetEnabled_ShouldReturnFalse_WhenControllerIsUnknown(string serial)
        {
            // Arrange
            var store = CreateStore();

            // Act
            var result = store.SetEnabled(serial, false);

            // Assert
            Assert.IsFalse(result);
            Assert.IsEmpty(store.GetAll());
        }

        #endregion

        #region Ignored ports

        [TestMethod]
        public void RememberIgnoredPort_ShouldPersistTheBoardAsDisabled_WhenPortGetsIgnored()
        {
            // Arrange
            var store = CreateStore();

            // Act
            store.RememberIgnoredPort("PORT-COM7", "Overhead Panel", "2341", "0042");

            // Assert
            var entry = CreateStore(persistedJson).GetAll()["PORT-COM7"];
            Assert.AreEqual("Overhead Panel", entry.Name);
            Assert.AreEqual(ControllerType.MobiFlight, entry.Type);
            Assert.IsFalse(entry.Enabled);
            Assert.AreEqual("2341", entry.VendorId);
            Assert.AreEqual("0042", entry.ProductId);
        }

        [TestMethod]
        public void Remove_ShouldForgetThePort_WhenPortIsNoLongerIgnored()
        {
            // Arrange
            var store = CreateStore();
            store.RememberIgnoredPort("PORT-COM7", "Overhead Panel", "2341", "0042");

            // Act
            store.Remove("PORT-COM7");

            // Assert
            Assert.DoesNotContain("PORT-COM7", CreateStore(persistedJson).GetAll().Keys);
        }

        #endregion

        #region Persistence

        [TestMethod]
        public void GetAll_ShouldReturnPersistedControllers_WhenJsonIsValid()
        {
            // Arrange
            var store = CreateStore("""{"MI-1":{"Name":"X-TOUCH MINI","Type":"Midi","Enabled":false}}""");

            // Act
            var all = store.GetAll();

            // Assert
            Assert.HasCount(1, all);
            Assert.AreEqual("X-TOUCH MINI", all["MI-1"].Name);
            Assert.AreEqual(ControllerType.Midi, all["MI-1"].Type);
            Assert.IsFalse(all["MI-1"].Enabled);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not json")]
        public void GetAll_ShouldReturnNoControllers_WhenJsonIsMissingOrInvalid(string json)
        {
            // Arrange
            var store = CreateStore(json);

            // Act
            var all = store.GetAll();

            // Assert
            Assert.IsEmpty(all);
        }

        [TestMethod]
        public void GetAll_ShouldReturnCopies_WhenCallerChangesAnEntry()
        {
            // Arrange
            var store = CreateStore();
            store.RegisterDetectedController("JS-1", "Alpha Flight Controls", ControllerType.Joystick, []);

            // Act
            store.GetAll()["JS-1"].Enabled = false;

            // Assert
            Assert.IsTrue(store.GetAll()["JS-1"].Enabled);
        }

        #endregion
    }
}
