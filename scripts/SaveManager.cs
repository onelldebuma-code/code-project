using Godot;
using System;
using System.Text.Json;
using System.IO; 

public partial class SaveManager : Node
{
	// --- Configuration ---
	private const string SAVE_FILE_NAME = "player_progress.json";
	private readonly string _savePath = ProjectSettings.GlobalizePath("user://" + SAVE_FILE_NAME);

	// FIX: Use a static property to hold the Singleton instance reference
	public static SaveManager Instance { get; private set; }

	// Global data accessible by all scripts.
	public static SaveData CurrentGameData { get; private set; } = new SaveData();

	public override void _Ready()
	{
		// FIX: Set the static instance reference on load.
		if (Instance == null)
		{
			Instance = this;
		}
		else
		{
			// Ensure only one SaveManager exists if accidentally instanced
			QueueFree();
			return;
		}
		
		LoadGame();
	}
	
	// --- Level Progress Management ---

	/// <summary>
	/// Marks the current level as complete and attempts to unlock the next one.
	/// This function MUST be called when a player finishes a level.
	/// </summary>
	public static void ReportLevelComplete(int levelNumber)
	{
		int arrayIndex = levelNumber - 2;

		// 1. Mark the specific level as complete.
		if (arrayIndex >= 0 && arrayIndex < CurrentGameData.CompletedStatus.Length)
		{
			CurrentGameData.CompletedStatus[arrayIndex] = true;
		}
		
		// 2. Unlock the next level (levelNumber + 1) if it's a new high score.
		int nextLevel = levelNumber + 1;
		
		if (nextLevel > CurrentGameData.HighestUnlockedLevel)
		{
			CurrentGameData.HighestUnlockedLevel = nextLevel; 
			GD.Print($"Level {levelNumber} completed. Highest unlocked level is now: {nextLevel}");
		}

		// 3. Save the new state to the disk immediately.
		// FIX: Use the guaranteed static Instance reference. This is reliable.
		if (Instance != null)
		{
			Instance.SaveGame(CurrentGameData);
		}
		else
		{
			GD.PrintErr("CRITICAL ERROR: SaveManager instance is not initialized. Cannot save game.");
		}
	}

	// --- File I/O Functions ---

	public Error SaveGame(SaveData dataToSave)
	{
		CurrentGameData = dataToSave;
		
		try
		{
			var options = new JsonSerializerOptions { WriteIndented = true };
			string jsonString = JsonSerializer.Serialize(dataToSave, options);

			using (var streamWriter = new StreamWriter(_savePath))
			{
				streamWriter.Write(jsonString);
			}

			GD.Print($"Game saved successfully to: {_savePath}");
			return Error.Ok;
		}
		catch (System.Exception e)
		{
			GD.PrintErr($"Failed to save game: {e.Message}");
			return Error.Failed;
		}
	}

	public SaveData LoadGame()
	{
		if (!File.Exists(_savePath))
		{
			GD.Print("No save file found. Initializing with default data.");
			CurrentGameData = new SaveData(); 
			return CurrentGameData;
		}

		try
		{
			string jsonString;
			using (var streamReader = new StreamReader(_savePath))
			{
				jsonString = streamReader.ReadToEnd();
			}

			var loadedData = JsonSerializer.Deserialize<SaveData>(jsonString);
			if (loadedData != null)
			{
				CurrentGameData = loadedData;
				GD.Print($"Game loaded successfully from: {_savePath}");
				return CurrentGameData;
			}
		}
		catch (System.Exception e)
		{
			GD.PrintErr($"Failed to load game: {e.Message}. Returning default data.");
		}
		
		CurrentGameData = new SaveData();
		return CurrentGameData;
	}
}
