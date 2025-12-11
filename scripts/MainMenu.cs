using Godot;
using System;

public partial class MainMenu : Control
{
	// ---- MAIN MENU BUTTONS ----
	private VBoxContainer mainButtons;
	private Button startButton;
	private Button optionsButton;
	private Button exitButton;

	// ---- OPTIONS PANEL ----
	private Panel optionsPanel;
	private VBoxContainer settingsVBoxContainer; 
	private HSlider volumeSlider;
	private CheckButton fullscreenButton;
	private Button backButton;

	// ---- SCALE OPTIONBUTTON ----
	private OptionButton scaleOption;

	public override void _Ready()
	{
		// ---------------------------------------------------
		// ---- GET MAIN MENU BUTTONS ----
		// ---------------------------------------------------
		mainButtons = GetNode<VBoxContainer>("MainButtons");
		startButton = mainButtons.GetNode<Button>("Button");
		optionsButton = mainButtons.GetNode<Button>("Button2");
		exitButton = mainButtons.GetNode<Button>("Button3");

		startButton.Pressed += OnStartPressed;
		optionsButton.Pressed += OnOptionsPressed;
		exitButton.Pressed += OnExitPressed;

		// ---------------------------------------------------
		// ---- GET OPTIONS PANEL AND SETTINGS CONTAINERS ----
		// ---------------------------------------------------
		optionsPanel = GetNode<Panel>("Options");
		optionsPanel.Visible = false;

		// 1. Get the main VBoxContainer that groups all settings.
		settingsVBoxContainer = optionsPanel.GetNode<VBoxContainer>("VBoxContainer");

		// 2. VOLUME SETUP: Get HSlider from its immediate parent, HBoxContainer
		var volumeHBox = settingsVBoxContainer.GetNode<HBoxContainer>("HBoxContainer");
		volumeSlider = volumeHBox.GetNode<HSlider>("HSlider");
		
		// 🌟 CRITICAL FIX: Set a default volume value (e.g., 80) and apply it immediately.
		// This ensures the Master Audio Bus is set to a proper volume before any scaling happens.
		volumeSlider.Value = 80; 
		OnVolumeChanged(volumeSlider.Value); 
		volumeSlider.ValueChanged += OnVolumeChanged;

		// 3. FULLSCREEN SETUP: Get CheckButton from its immediate parent, HBoxContainer2
		var fullscreenHBox = settingsVBoxContainer.GetNode<HBoxContainer>("HBoxContainer2");
		fullscreenButton = fullscreenHBox.GetNode<CheckButton>("FullscreenButton");
		if (fullscreenButton != null)
		{
			fullscreenButton.ButtonPressed =
				DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
			fullscreenButton.Toggled += OnFullscreenToggled;
		}

		// 4. BACK BUTTON SETUP (still a direct child of optionsPanel)
		backButton = optionsPanel.GetNodeOrNull<Button>("Back"); 
		if (backButton != null)
			backButton.Pressed += OnBackPressed;

		// 5. SCALE SETUP: Get OptionButton from its immediate parent, HBoxContainer3
		var scaleHBox = settingsVBoxContainer.GetNode<HBoxContainer>("HBoxContainer3");
		scaleOption = scaleHBox.GetNode<OptionButton>("ScaleOption");
		scaleOption.Clear();
		scaleOption.AddItem("100%", 100);
		scaleOption.AddItem("75%", 75);
		scaleOption.AddItem("50%", 50);
		scaleOption.AddItem("25%", 25);
		
		scaleOption.ItemSelected += OnScaleSelected;

		// Set default scale (100%) and apply it immediately.
		scaleOption.Select(0);
		OnScaleSelected(0); 

		// Initial visibility
		mainButtons.Visible = true;
		optionsPanel.Visible = false;
	}

	// --------------------------------------------------------------------------------
	// ---- MAIN MENU BUTTON FUNCTIONS ----
	// --------------------------------------------------------------------------------
	private void OnStartPressed()
	{
		GD.Print("Start pressed!");
		GetTree().ChangeSceneToFile("res://scenes/level_select_menu.tscn");
	}

	private void OnOptionsPressed()
	{
		GD.Print("Options pressed!");
		mainButtons.Visible = false;
		optionsPanel.Visible = true;
	}

	private void OnExitPressed()
	{
		GD.Print("Exit pressed!");
		GetTree().Quit();
	}

	// --------------------------------------------------------------------------------
	// ---- OPTIONS PANEL FUNCTIONS ----
	// --------------------------------------------------------------------------------
	private void OnVolumeChanged(double value)
	{
		// This function ONLY controls the Master Audio Bus volume.
		float linear = (float)value / 100f;
		float db = Mathf.LinearToDb(linear);
		AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Master"), db);
	}

	private void OnFullscreenToggled(bool pressed)
	{
		if (pressed)
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
		else
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
	}

	private void OnBackPressed()
	{
		optionsPanel.Visible = false;
		mainButtons.Visible = true;
	}

	// --------------------------------------------------------------------------------
	// ---- SCALE CONTROL FUNCTION ----
	// --------------------------------------------------------------------------------
	private void OnScaleSelected(long index)
	{
		// This function ONLY controls the viewport scale.
		int percent = scaleOption.GetItemId((int)index);

		float scale = percent / 100f;
		GetTree().Root.ContentScaleFactor = scale;

		GD.Print($"Scale set to: {percent}%");
	}
}
