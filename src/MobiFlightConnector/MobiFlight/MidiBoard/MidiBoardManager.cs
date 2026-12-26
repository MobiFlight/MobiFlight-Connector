using M;
using MobiFlight.Base;
using MobiFlight.Controllers;
using MobiFlight.UI.Dialogs;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MobiFlight
{
    public class MidiBoardManager
    {
        // Set to true if any errors occurred when loading the definition files.
        // Used as part of the unit test automation to determine if the checked-in
        // JSON files are valid.
        public bool LoadingError = false;

        public event EventHandler Connected;
        public event ButtonEventHandler OnButtonPressed;      
        private readonly List<MidiBoard> MidiBoards = new List<MidiBoard>();
        private readonly List<MidiBoard> ExcludedMidiBoards = new List<MidiBoard>();        
        private readonly List<MidiBoard> BoardsToBeRemoved = new List<MidiBoard>();
        public readonly Dictionary<string, MidiBoardDefinition> Definitions = new Dictionary<string, MidiBoardDefinition>();
        public readonly Dictionary<string, List<MidiBoardDefinition>> VariantDefinitions = new Dictionary<string, List<MidiBoardDefinition>>();
        private readonly Timer ProcessTimer = new System.Windows.Forms.Timer();
        private int CheckAttachedRemovedCounter = 0;

        /// <summary>Produces HOLD/REPEAT/LONG_RELEASE from MIDI boards' raw PRESS/RELEASE events.</summary>
        private readonly SyntheticButtonEventGenerator VirtualButtonEvents = new SyntheticButtonEventGenerator();

        private readonly ControllerSettingsStore controllerSettings;

        public MidiBoardManager() : this(ControllerSettingsStore.Default)
        {
        }

        public MidiBoardManager(ControllerSettingsStore controllerSettings)
        {
            ArgumentNullException.ThrowIfNull(controllerSettings);
            this.controllerSettings = controllerSettings;

            MobiFlight.Joysticks.ControllerDefinitionMigrator.MigrateMidiControllers();
            Load();
            ProcessTimer.Interval = 50;
            ProcessTimer.Tick += ProcessTimer_Tick;

            VirtualButtonEvents.OnSyntheticEvent += (s, e) => OnButtonPressed?.Invoke(s, e);
        }

        private List<string> CollectErrorsInInputDefinition(MidiBoardDefinition def)
        {
            List<string> errorMessages = new List<string>();

            foreach (var item in def.Inputs)
            {
                if (item.LabelIds.Length != item.MessageIds.Count)
                    errorMessages.Add($"{item.Label}: Number of LabelIds unequal to number of MessageIds");
            }

            return errorMessages;
        }

        private List<string> CollectErrorsInOutputDefinition(MidiBoardDefinition def)
        {
            List<string> errorMessages = new List<string>();        
            
            if (def.Outputs == null) return errorMessages;
            
            foreach (var item in def.Outputs)
            {
                if (item.LabelIds.Length != item.MessageIds.Count)
                    errorMessages.Add($"{item.Label}: Number of LabelIds unequal to number of MessageIds");
                if (!string.IsNullOrEmpty(item.RelatedInputLabel))
                {
                    if (item.RelatedIds.Length != item.MessageIds.Count)
                        errorMessages.Add($"{item.Label}: Number of RelatedIds unequal to number of MessageIds");
                }
            }

            return errorMessages;
        }


        private List<string> CollectAndLogDefinitionErrors(MidiBoardDefinition def)
        {
            List<string> errorMessages = new List<string>();
            errorMessages.AddRange(CollectErrorsInInputDefinition(def));
            errorMessages.AddRange(CollectErrorsInOutputDefinition(def));
            foreach (var error in errorMessages)
            {
                Log.Instance.log($"[{def.InstanceName}]: {error}", LogSeverity.Error);
            }
            return errorMessages;            
        }


        private void Load()
        {
            // Do the initial loading and validation against the schema
            var jsonFiles = Directory.GetFiles("MidiBoards", "*.midiboard.json", SearchOption.AllDirectories);
            var schemaFilePath = "MidiBoards/mfmidiboard.schema.json";
            var rawDefinitions = JsonBackedObject.LoadDefinitions<MidiBoardDefinition>(
                jsonFiles,
                schemaFilePath,
                onSuccess: (midiboard, definitionFile) => Log.Instance.log($"Loaded midiBoard definition for {midiboard.InstanceName}", LogSeverity.Debug),
                onError: () => LoadingError = true
            );

            foreach (var definition in rawDefinitions)
            {
                // Additional validation that can't be done via json schema. If there are any errors
                // they were already logged and we can just skip adding this definition to the list of
                // loaded definitions.
                if (CollectAndLogDefinitionErrors(definition).Count != 0)
                {
                    LoadingError = true;
                    continue;
                }

                if (!VariantDefinitions.TryGetValue(definition.InstanceName, out var variants))
                {
                    variants = new List<MidiBoardDefinition>();
                    VariantDefinitions[definition.InstanceName] = variants;
                }

                bool duplicateVariant = variants.Exists(v =>
                    string.Equals(v.DefinitionId ?? string.Empty, definition.DefinitionId ?? string.Empty, StringComparison.OrdinalIgnoreCase));
                if (duplicateVariant)
                {
                    Log.Instance.log($"[{definition.InstanceName}]: Duplicate DefinitionId '{definition.DefinitionId ?? "<default>"}' ignored.", LogSeverity.Warn);
                    continue;
                }
                variants.Add(definition);

                // Preserve historical/default definition (unnamed or Standard) as primary fallback.
                if (!Definitions.ContainsKey(definition.InstanceName) || string.IsNullOrEmpty(definition.DefinitionId))
                {
                    Definitions[definition.InstanceName] = definition;
                }
            }
        }

        public List<MidiBoardDefinition> GetVariantsForInstance(string instanceName)
        {
            if (string.IsNullOrEmpty(instanceName) || !VariantDefinitions.TryGetValue(instanceName, out var variants))
                return new List<MidiBoardDefinition>();
            return new List<MidiBoardDefinition>(variants);
        }

        public MidiBoardDefinition ResolveDefinition(string instanceName, string boardSerial)
        {
            if (string.IsNullOrEmpty(instanceName)) return null;
            string selectedId = controllerSettings.GetDefinitionId(boardSerial);
            if (!string.IsNullOrEmpty(selectedId) && VariantDefinitions.TryGetValue(instanceName, out var variants))
            {
                var match = variants.Find(v => string.Equals(v.DefinitionId, selectedId, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            return Definitions.TryGetValue(instanceName, out var def) ? def : null;
        }

        public bool AreMidiBoardsConnected()
        {
            return MidiBoards.Count > 0;
        }
      
        public void Startup()
        {
            ProcessTimer.Start();
        }

        private void ProcessTimer_Tick(object sender, EventArgs e)
        {    
            foreach (var board in BoardsToBeRemoved)
            {
                MidiBoards.Remove(board);
            }
            BoardsToBeRemoved.Clear();
            
            foreach (var mb in MidiBoards)
            {
                mb.ProcessMessages();
            }
            UpdateOnAttachedOrRemovedMidiBoards();           
        }

        private void UpdateOnAttachedOrRemovedMidiBoards()
        {
            CheckAttachedRemovedCounter++;
            // Check every 2 seconds
            if (CheckAttachedRemovedCounter < 40) return;   
            
            CheckAttachedRemovedCounter = 0;
            if (MidiDevice.InputsCount == (MidiBoards.Count + ExcludedMidiBoards.Count)) return;

            Log.Instance.log($"Change in MIDI Board Setup detected.", LogSeverity.Info);
            foreach (var mb in MidiBoards)
            {
                mb.Shutdown();
            }
            MidiBoards.Clear();
            Connect();                      
        }

        public void Stop()
        {
            VirtualButtonEvents.Stop();
            foreach (var mb in MidiBoards)
            {
                mb.Stop();
            }           
        }

        public void Shutdown()
        {
            ProcessTimer.Stop();
            VirtualButtonEvents.Stop();
            foreach (var mb in MidiBoards)
            {
                mb.Shutdown();
            }  
            MidiBoards.Clear();
            ExcludedMidiBoards.Clear();
        }

        public virtual List<MidiBoard> GetMidiBoards()
        {
            return MidiBoards;
        }

        public List<MidiBoard> GetExcludedMidiBoards()
        {
            return ExcludedMidiBoards;
        }

        public void Connect()
        {
            // Midi input and output devices can reliably only be correlated via the name.
            // Several midi devices of the same type lead to identical names in input and output list.
            // Strategy:
            // Enumerate midi input devices, try to find and remove corresponding first output device.
            // If input device with same type is found again, append _2, _3 and so on to registered name.
            // Example:
            // Inputs : "X-TOUCH MINI", "MPD218", "X-TOUCH MINI", "KORGCONTROL"
            // Outputs: "MS Wavetable Synth", "X-TOUCH MINI", "MPD218", "X-TOUCH MINI"
            // -> Leads to MidiBoards: "X-TOUCH MINI", "MPD218", "X-TOUCH MINI_2", "KORGCONTROL" 
            Dictionary<string, int> registeredBoards = new Dictionary<string, int>();
            var inputList = new List<MidiInputDevice>(MidiDevice.Inputs);
            var outputList = new List<MidiOutputDevice>(MidiDevice.Outputs);
            inputList.ForEach(i => { Log.Instance.log($"Found MidiInput: {i.Name}, Index: {i.Index}.", LogSeverity.Debug); });
            outputList.ForEach(o => { Log.Instance.log($"Found MidiOutput: {o.Name}, Index {o.Index}.", LogSeverity.Debug); });

            MidiBoards?.Clear();
            ExcludedMidiBoards?.Clear();
            List<string> settingsExcludedBoards = JsonConvert.DeserializeObject<List<string>>(Properties.Settings.Default.ExcludedMidiBoards);

            while (inputList.Count > 0)
            {
                MidiInputDevice midiInput = inputList[0];
                MidiOutputDevice midiOutput = null;                
                string instanceName = midiInput.Name;
                inputList.RemoveAt(0);
                string boardName = instanceName;
                if (registeredBoards.ContainsKey(instanceName))
                {
                    boardName += $"_{++registeredBoards[instanceName]}";
                }
                else
                {
                    registeredBoards[instanceName] = 1;
                }

                string boardSerial = MidiBoard.SerialPrefix + boardName.GenerateSimpleHash().ToString();
                MidiBoardDefinition def = ResolveDefinition(instanceName, boardSerial);
                string outputName = (def != null && !string.IsNullOrEmpty(def.DifferingOutputName)) ? def.DifferingOutputName : instanceName;

                int index = outputList.FindIndex(o => o.Name == outputName);
                if (index >= 0)
                {
                    midiOutput = outputList[index];
                    outputList.RemoveAt(index);                   
                }
                                    
                MidiBoard mb = new MidiBoard(midiInput, midiOutput, boardName, def);

                if (!TryExcludeMidiBoard(mb, settingsExcludedBoards))
                {
                    ConnectBoard(mb);
                }
            }

            if (AreMidiBoardsConnected())
            {
                Connected?.Invoke(this, null);
            }
        }

        /// <summary>Adds the board to the exclusion list if the user disabled it. Returns true when excluded.</summary>
        /// <param name="legacyExcludedBoards">Name-based exclusions of older versions, migrated on first sight.</param>
        internal bool TryExcludeMidiBoard(MidiBoard board, List<string> legacyExcludedBoards)
        {
            var isEnabled = controllerSettings.RegisterDetectedController(board.Serial, board.Name, Controllers.ControllerType.Midi, legacyExcludedBoards);
            if (isEnabled) return false;

            Log.Instance.log($"Ignore attached Midi Device: {board.Name}.", LogSeverity.Info);
            ExcludedMidiBoards.Add(board);
            return true;
        }

        private void ConnectBoard(MidiBoard board)
        {
            try
            {
                board.Connect();
                board.OnDisconnected += Mb_OnDisconnected;
                board.OnButtonPressed += Mb_OnButtonPressed;
                MidiBoards.Add(board);
                Log.Instance.log($"Adding attached Midi Device: {board.Name},  HasMidiOutput: {board.HasMidiOutput}.", LogSeverity.Info);
            }
            catch (MidiBoardInUsageByOtherProcessException ex)
            {
                ExcludedMidiBoards.Add(board);
                TimeoutMessageDialog tmd = new TimeoutMessageDialog
                {
                    HasCancelButton = false,
                    StartPosition = FormStartPosition.CenterParent,
                    Message = string.Format(i18n._tr("uiMessageMidiBoardInUsageByOtherProcess"), board.Name),
                    Text = i18n._tr("Hint")
                };
                tmd.ShowDialog();
            }
        }

        private void Mb_OnDisconnected(object sender, EventArgs e)
        {
            MidiBoard mb = sender as MidiBoard;
            Log.Instance.log($"MidiBoard disconnected: {mb.Name}.", LogSeverity.Error);
            BoardsToBeRemoved.Add(mb);                    
        }

        private void Mb_OnButtonPressed(object sender, InputEventArgs e)
        {
            foreach (var classified in VirtualButtonEvents.Observe(e))
            {
                OnButtonPressed?.Invoke(sender, classified);
            }
        }

        /// <summary>See SyntheticButtonEventGenerator.ResolveTimings.</summary>
        public void SetButtonTimingsResolver(Func<InputEventArgs, List<ButtonTimings>> resolver)
        {
            VirtualButtonEvents.ResolveTimings = resolver;
        }

        public virtual MidiBoard GetMidiBoardBySerial(string serial)
        {
            MidiBoard result = null;
            result = MidiBoards.Find(mb => mb.Serial == serial);
            return result;
        }

        public string MapDeviceNameToLabel(string boardName, string deviceName)
        {
            if (Definitions.TryGetValue(boardName, out MidiBoardDefinition definition)) 
            { 
                return definition.MapDeviceNameToLabel(deviceName);
            }

            return deviceName;
        }

        public Dictionary<String, int> GetStatistics()
        {
            var result = new Dictionary<string, int>
            {
                ["MidiBoards.Count"] = MidiBoards.Count()
            };
            foreach (MidiBoard mb in MidiBoards)
            {
                string key = "MidiBoard.Model." + mb.Name;

                if (!result.ContainsKey(key)) 
                    result[key] = 0;
                result[key] += 1;
            }
            return result;
        }
    }
}
