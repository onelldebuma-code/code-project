using Godot;
using System;

public partial class Level3 : Node2D  // <--- CHANGED
{
	// --- Configuration Constants ---
	private const int CurrentLevelNumber = 3; // <--- CHANGED
	private const string LevelSelectMenuPath = "res://scenes/level_select_menu.tscn";
	private const string VictoryScenePath = "res://scenes/VictoryScreen.tscn";
	
	// CRITICAL FIX 1: Define the path for the CURRENT level explicitly
	private const string CurrentLevelPath = "res://Levels/level3.tscn"; // <--- CHANGED
	
	// CRITICAL FIX 2: Use the same prefix as LevelSelectMenu for consistency
	private const string LevelScenePathPrefix = "res://Levels/level";
	
	// State variable to prevent double-completion
	private bool _isLevelCompleted = false;

	// Resource reference loaded once for efficiency
	private readonly PackedScene _victoryScreenScene = GD.Load<PackedScene>(VictoryScenePath); 

	// Player reference (NOTE: Ensure 'Player' is the correct C# class name)
	private Player _player;  

	public override void _Ready()
	{
		GD.Print($"Level {CurrentLevelNumber} loaded.");
		
		// 1. Level-Specific Player Configuration:
		// Example: Apply a stronger temporary buff for Level 3
		// if (_player != null)
		// {
		// 	_player.ApplyEffect(damageMultiplier: 3, duration: 8.0f);
		// 	GD.Print("Player received a powerful temporary buff for Level 3!");
		// }

		// Ensure the path to your Player node is correct
		_player = GetNodeOrNull<Player>("Player");
		if (_player == null)
		{
			GD.PrintErr("FATAL ERROR: Player node not found under the expected path 'Player'.");
		}
	}
	
	/// <summary>
	/// Helper method to dynamically generate the path for the next level.
	/// </summary>
	private string GetNextLevelPath(int currentLevel)
	{
		int nextLevel = currentLevel + 1;
		// Construct the path for the next level scene (e.g., level4.tscn)
		string path = $"{LevelScenePathPrefix}{nextLevel}.tscn"; 
		
		if (ResourceLoader.Exists(path))
		{
			return path;
		}
		
		// If level4.tscn does not exist, return an empty string, signaling the end of the game.
		return string.Empty; 
	}
	
	/// <summary>
	/// This function is called by the Enemy when the player wins (enemy is defeated).
	/// </summary>
	public void OnPlayerWins()
	{
		if (_isLevelCompleted)
		{
			return;
		}
		_isLevelCompleted = true;

		var tree = GetTree();
		if (tree == null)
		{
			GD.PrintErr("Error: Cannot access SceneTree during OnPlayerWins.");
			return;
		}
		
		// 1. Progress Update & Saving Logic
		SaveManager.ReportLevelComplete(CurrentLevelNumber);
		GD.Print($"Level {CurrentLevelNumber} completed. Level {CurrentLevelNumber + 1} unlocked. Progress saved!");
		
		// 2. Determine Next Scene Path
		string nextLevelPath = GetNextLevelPath(CurrentLevelNumber);
		
		
		// 3. Instantiate and Display the Victory Scene
		if (_victoryScreenScene == null)
		{
			GD.PrintErr("FATAL ERROR: Victory scene resource failed to load. Falling back to Level Select.");
			tree.ChangeSceneToFile(LevelSelectMenuPath);
			return;
		}

		// Instantiate the scene and ensure it is the correct type
		if (_victoryScreenScene.Instantiate() is VictoryScreen victoryScreenInstance)
		{
			// Add the screen instance as a child to the root to ensure it overlays everything
			tree.Root.AddChild(victoryScreenInstance);

			// Use the score from the SaveData.
			int finalScore = SaveManager.CurrentGameData.Score;
			
			// CRITICAL FIX 3: Pass the CurrentLevelPath as the second argument
			victoryScreenInstance.DisplayVictory(
				finalScore, 
				CurrentLevelPath,  
				nextLevelPath      
			);
		}
		else
		{
			GD.PrintErr($"FATAL ERROR: Failed to instantiate VictoryScreen or cast it to type 'VictoryScreen'. Please check your scene setup.");
		}
	}
}
