using Godot;

using System;



public class SaveData

{

public string CurrentLevelName { get; set; } = "level1"; 


// FIX: Change default to 0. 

// This ensures that only Level 1 is unlocked (0 + 1 = 1) at the start.

public int HighestUnlockedLevel { get; set; } = 0; 



// Array size should typically match TotalLevels (4)

// FIX: Removed the explicit size [4] when providing initial values {false, ...}

public bool[] CompletedStatus { get; set; } = new bool[] {false, false, false, false}; 


// Ensure these fields are present to avoid compilation errors in Level1.cs

public float PlayerHealth { get; set; } = 100f;

public Vector2 PlayerPosition { get; set; } = Vector2.Zero;

public int Score { get; set; } = 0;

}
