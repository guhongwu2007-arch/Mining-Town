using System;
using System.IO;
using UnityEngine;

namespace MiningTown
{
    [DisallowMultipleComponent]
    public sealed class SaveManager : MonoBehaviour
    {
        public SaveData State { get; private set; }
        public string Status { get; private set; }
        public bool HasUnsavedChanges { get; private set; }
        public string SavePath { get { return repository.FilePath; } }
        public string ExportPath { get; private set; }
        public event Action StateChanged;
        private SaveRepository repository;

        private void Awake()
        {
            string folder = Path.Combine(Application.persistentDataPath, "MiningTownSavePrototype");
            repository = new SaveRepository(Path.Combine(folder, "save.json"), new UnitySaveJsonCodec());
            ExportPath = Path.Combine(folder, "Exports", "MiningTownExport.json");
            State = SaveData.NewGame();
            Status = File.Exists(SavePath) || File.Exists(repository.BackupPath)
                ? "A save exists. Press M, then Load to continue."
                : "Talk to Nora by the old miner's house [E]. Gold bundles each hold 2 wood. Find the townspeople on your map [N].";
            Debug.Log("Mining Town save file: " + SavePath);
        }

        public void Collect(int nodeId)
        {
            string message;
            if (GameRules.TryCollect(State, nodeId, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void RepairBuilding(string buildingId)
        {
            string message;
            if (GameRules.TryRepairBuilding(State, buildingId, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void RepairBridge()
        {
            string message;
            if (GameRules.TryRepairBridge(State, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void ClearForestTrail()
        { string message; bool changed = ExpansionRules.TryClearTrail(State, out message); FinishAction(changed, message); }

        public void RecoverSupply(string id)
        { string message; bool changed = ExpansionRules.TryRecover(State, id, out message); FinishAction(changed, message); }

        public void InspectLandmark(string id)
        { string message; bool changed = ExpansionRules.TryInspect(State, id, out message); FinishAction(changed, message); }

        public void RestorePower()
        { string message; bool changed = ExpansionRules.TryRestorePower(State, out message); FinishAction(changed, message); }

        public bool ChangeTown(TownAction action)
        {
            string message;
            bool changed = TownNpcRules.TryChangeTown(action, State, out message);
            FinishAction(changed, message);
            return changed;
        }

        private void FinishAction(bool changed, string message)
        { if (changed) { HasUnsavedChanges = true; Notify(); } Status = message; }

        public void RecordMinecart(int score, int streak)
        {
            if (!State.bridgeRepaired) return;
            State.minecartRounds++;
            State.minecartBestScore = Math.Max(State.minecartBestScore, Math.Max(0, Math.Min(6, score)));
            State.minecartBestStreak = Math.Max(State.minecartBestStreak, Math.Min(State.minecartRounds, streak));
            FinishAction(true, "The miner shares his supply map. Recover the 3 electrical parts across the north bank.");
        }

        public void RecordActiveTime(float seconds)
        {
            if (seconds <= 0 || !WorldLayout.Finite(seconds)) return;
            State.activePlaySeconds += Math.Min(seconds, 0.1f);
            HasUnsavedChanges = true;
        }

        public void ShowMessage(string message) { Status = message; }

        public void MovePlayer(float dx, float dz)
        { if (GameRules.TryMove(State, dx, dz)) HasUnsavedChanges = true; }

        public void ShowMineMessage() { Status = GameRules.MineMessage; }

        public void SaveLocal()
        {
            try
            {
                repository.Save(State);
                HasUnsavedChanges = false;
                Status = "Game saved.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Save failed: " + ex.Message; Debug.LogWarning(Status); }
        }

        public void LoadLocal()
        {
            SaveData loaded;
            string message;
            if (repository.TryLoad(out loaded, out message))
            {
                State = loaded;
                HasUnsavedChanges = false;
                Notify();
            }
            Status = message;
        }

        public void ExportJson()
        {
            try
            {
                repository.Export(State, ExportPath);
                Status = "Saved game exported. Open Folder to find or copy it.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Export failed: " + ex.Message; }
        }

        public void ImportJson()
        {
            try
            {
                SaveData imported = repository.Import(ExportPath);
                State = imported;
                HasUnsavedChanges = true;
                Notify();
                Status = "Saved game imported. Click Save to keep it as your local save.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Import failed; current progress kept. " + ex.Message; }
        }

        public void NewSession()
        {
            State = SaveData.NewGame();
            HasUnsavedChanges = true;
            Status = "Fresh session. Your saved file is unchanged until you click Save.";
            Notify();
        }

        public void OpenSaveFolder()
        {
            try
            {
                string directory = Path.GetDirectoryName(ExportPath);
                Directory.CreateDirectory(directory);
                Application.OpenURL(new Uri(directory + Path.DirectorySeparatorChar).AbsoluteUri);
                Status = "Opened the Exports folder. The main save.json is one folder above.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Could not open folder: " + ex.Message; }
        }

        private void Notify() { if (StateChanged != null) StateChanged(); }
    }
}
