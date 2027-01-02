using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.Controllers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace MobiFlight.Tests
{
    [TestClass]
    public class MidiBoardVariantTests
    {
        private static MidiBoardManager CreateManagerWithStore(ControllerSettingsStore store)
        {
            var mgr = (MidiBoardManager)RuntimeHelpers.GetUninitializedObject(typeof(MidiBoardManager));
            typeof(MidiBoardManager).GetField("controllerSettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(mgr, store);
            typeof(MidiBoardManager).GetField("Definitions", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!.SetValue(mgr, new Dictionary<string, MidiBoardDefinition>());
            typeof(MidiBoardManager).GetField("VariantDefinitions", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!.SetValue(mgr, new Dictionary<string, List<MidiBoardDefinition>>());
            return mgr;
        }

        private static void RegisterVariant(MidiBoardManager mgr, MidiBoardDefinition def)
        {
            if (!mgr.VariantDefinitions.TryGetValue(def.InstanceName, out var list))
            {
                list = new List<MidiBoardDefinition>();
                mgr.VariantDefinitions[def.InstanceName] = list;
            }
            list.Add(def);
            if (!mgr.Definitions.ContainsKey(def.InstanceName) || string.IsNullOrEmpty(def.DefinitionId))
                mgr.Definitions[def.InstanceName] = def;
        }

        [TestMethod]
        public void ResolveDefinition_DefaultsToLegacyStandardAndPersistsExplicitVariantPerSerial()
        {
            string persisted = "{}";
            var store = new ControllerSettingsStore(() => persisted, s => persisted = s);
            var mgr = CreateManagerWithStore(store);

            var stdDef = new MidiBoardDefinition { InstanceName = "X-TOUCH MINI", EncoderNeutralPosition = 64, InitialLayer = "A" };
            var mcDef = new MidiBoardDefinition { InstanceName = "X-TOUCH MINI", DefinitionId = "behringer.xtouch-mini.mackie", DisplayName = "X-Touch Mini (MC)", EncoderNeutralPosition = 0 };
            RegisterVariant(mgr, mcDef);
            RegisterVariant(mgr, stdDef);

            string serial1 = MidiBoard.SerialPrefix + "X-TOUCH MINI".GenerateSimpleHash().ToString();
            string serial2 = MidiBoard.SerialPrefix + "X-TOUCH MINI_2".GenerateSimpleHash().ToString();

            store.RegisterDetectedController(serial1, "X-TOUCH MINI", ControllerType.Midi, new string[0]);
            store.RegisterDetectedController(serial2, "X-TOUCH MINI_2", ControllerType.Midi, new string[0]);

            // Default fallback is Standard (never silently switches to MC)
            Assert.AreSame(stdDef, mgr.ResolveDefinition("X-TOUCH MINI", serial1));
            Assert.AreSame(stdDef, mgr.ResolveDefinition("X-TOUCH MINI", serial2));

            // Select MC for board 1 only; board 2 stays Standard
            Assert.IsTrue(store.SetDefinitionId(serial1, "behringer.xtouch-mini.mackie"));
            Assert.AreSame(mcDef, mgr.ResolveDefinition("X-TOUCH MINI", serial1));
            Assert.AreSame(stdDef, mgr.ResolveDefinition("X-TOUCH MINI", serial2));

            // Persistence across store reload (simulating restart/reconnect)
            var reloadedStore = new ControllerSettingsStore(() => persisted, s => persisted = s);
            var mgr2 = CreateManagerWithStore(reloadedStore);
            RegisterVariant(mgr2, mcDef);
            RegisterVariant(mgr2, stdDef);
            Assert.AreSame(mcDef, mgr2.ResolveDefinition("X-TOUCH MINI", serial1));
            Assert.AreSame(stdDef, mgr2.ResolveDefinition("X-TOUCH MINI", serial2));
            Assert.AreEqual(2, mgr2.GetVariantsForInstance("X-TOUCH MINI").Count);
        }

        [TestMethod]
        public void JsonBackedObject_LoadsCoexistingStandardAndMcDefinitionsFromDisk()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "mf_variant_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmpDir);
            try
            {
                string stdPath = Path.Combine(tmpDir, "xtouch.midiboard.json");
                string mcPath = Path.Combine(tmpDir, "xtouch.mc.midiboard.json");
                string schemaPath = Path.Combine(AppContext.BaseDirectory, "MidiBoards", "mfmidiboard.schema.json");

                File.WriteAllText(stdPath, @"{
  ""InstanceName"": ""X-TOUCH MINI"",
  ""EncoderNeutralPosition"": 64,
  ""InitialLayer"": ""A"",
  ""Inputs"": [{ ""Label"": ""Button %"", ""LabelIds"": [""1""], ""InputType"": ""Button"", ""MessageType"": ""Note"", ""MessageChannel"": 11, ""MessageIds"": [8] }]
}");
                File.WriteAllText(mcPath, @"{
  ""InstanceName"": ""X-TOUCH MINI"",
  ""DefinitionId"": ""behringer.xtouch-mini.mackie"",
  ""DisplayName"": ""Behringer X-Touch Mini (Mackie Control)"",
  ""EncoderNeutralPosition"": 0,
  ""Inputs"": [{ ""Label"": ""Button %"", ""LabelIds"": [""1""], ""InputType"": ""Button"", ""MessageType"": ""Note"", ""MessageChannel"": 1, ""MessageIds"": [89] }]
}");

                bool hadError = false;
                var loaded = JsonBackedObject.LoadDefinitions<MidiBoardDefinition>(
                    new[] { stdPath, mcPath },
                    schemaPath,
                    onSuccess: (_, _) => { },
                    onError: () => hadError = true);

                Assert.IsFalse(hadError);
                Assert.AreEqual(2, loaded.Count);
                Assert.AreEqual("behringer.xtouch-mini.mackie", loaded[1].DefinitionId ?? loaded[0].DefinitionId);
            }
            finally
            {
                if (Directory.Exists(tmpDir))
                    Directory.Delete(tmpDir, true);
            }
        }

        [TestMethod]
        public void ResolveDefinition_FallsBackToStandardWhenSavedVariantIsMissing()
        {
            string persisted = "{}";
            var store = new ControllerSettingsStore(() => persisted, s => persisted = s);
            var mgr = CreateManagerWithStore(store);

            var std = new MidiBoardDefinition { InstanceName = "X-TOUCH MINI", EncoderNeutralPosition = 64 };
            var mc = new MidiBoardDefinition
            {
                InstanceName = "X-TOUCH MINI",
                DefinitionId = "behringer.xtouch-mini.mackie",
                DisplayName = "Mackie Control (MC)",
                EncoderNeutralPosition = 0
            };
            RegisterVariant(mgr, mc);
            RegisterVariant(mgr, std);

            store.RegisterDetectedController("MI-1", "X-TOUCH MINI", ControllerType.Midi, new string[0]);
            Assert.IsTrue(store.SetDefinitionId("MI-1", "behringer.deleted.variant"));
            Assert.IsFalse(store.SetDefinitionId("MI-UNKNOWN", "behringer.xtouch-mini.mackie"));

            var resolved = mgr.ResolveDefinition("X-TOUCH MINI", "MI-1");

            Assert.AreSame(std, resolved);
        }
    }
}
