using Godot;
using System;
using System.Linq;

// PlayerState enum must be accessible, assuming it's in the same namespace or file scope.
public partial class Enemy : Area2D
{
	// --- Animation Constants ---
	private const float DEATH_ANIMATION_SPEED = 0.5f; // Play the dead animation at half speed (slower)
	
	// --- Bomb Attack Constants ---
	private const int BOMB_ATTACK_THRESHOLD = 5; // Trigger special attack every 5 normal attacks
	private const int BOMB_DAMAGE = 15;

	// --- Upgrade Constants ---
	private const int UPGRADE_HEALTH_THRESHOLD = 50; // Health at which the upgrade is triggered
	private const int UPGRADED_DAMAGE = 10; // New normal attack damage after upgrade
	
	// --- Healing Constants ---
	private const float HEAL_THRESHOLD_PERCENT = 0.20f; // Trigger heal at or below 20%
	private const float HEAL_TARGET_PERCENT = 0.50f; // Heal up to 50%
	
	// --- Node References (Non-nullable, assumed to exist) ---
	private AnimatedSprite2D _animatedSprite2D;
	private AnimationPlayer _animationPlayer;
	private Area2D _attackArea;
	private Timer _attackTimer;
	private CollisionShape2D _collisionShape2D; // Main Enemy Collision Shape
	private ProgressBar _healthBar;
	private CollisionShape2D _attackCollisionShape; // Collision Shape of the AttackArea

	// --- Custom Refearences ---
	private Player _playerCharacter; 

	// 🏃 Enemy Movement Properties (GDScript @export)
	[Export] public float Speed { get; set; } = 500.0f;
	[Export] public float AttackRange { get; set; } = 50.0f;
	
	// --- Health and Damage Variables ---
	[Export] public int MaxHealth { get; set; } = 100;
	[Export] public int Damage { get; set; } = 5; // Base normal attack damage
	public int CurrentHealth { get; private set; }
	
	// --- State Variables ---
	public Vector2 PlayerPosition { get; set; } = Vector2.Zero;
	public bool Dead { get; private set; } = false;
	public bool IsAttacking { get; private set; } = false;
	private bool _damageDealt = false; // Tracks if damage has been dealt in the CURRENT enemy attack cycle
	
	// --- New State Variables for Upgrade/Pattern / Healing ---
	private bool _isUpgrading = false; // Prevents movement and attack during upgrade animation
	private bool _isUpgraded = false; // Ensures the upgrade only happens once
	private bool _isHurt = false; // Prevents movement/attack while playing the hit animation
	private bool _isHealing = false; // Prevents movement/attack during healing
	private bool _healUsed = false; // Tracks if the heal has been used
	private int _attackCounter = 0; // Tracks normal attacks made since last bomb
	private int _currentAttackDamage; // Damage to be returned by GetAttackDamage() for the current hit frame

	public override void _Ready()
	{
		// Initialize health and current damage
		CurrentHealth = MaxHealth;
		_currentAttackDamage = Damage; // Default damage is 5
		
		// Initialize nodes
		_animatedSprite2D = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_animationPlayer = GetNode<AnimationPlayer>("AnimationPlayer");
		_attackArea = GetNode<Area2D>("AttackArea");
		_attackTimer = GetNode<Timer>("AttackTimer");
		_collisionShape2D = GetNode<CollisionShape2D>("CollisionShape2D");

		_attackCollisionShape = _attackArea.GetNode<CollisionShape2D>("CollisionShape2D");
		_attackCollisionShape.Disabled = true;

		// --- HEALTH BAR INITIALIZATION ---
		_healthBar = GetNode<ProgressBar>("HealthBar");
		_healthBar.MaxValue = MaxHealth;
		_healthBar.Value = CurrentHealth;

		// Find the player
		var player = GetTree().GetFirstNodeInGroup("player");
		if (player is Player playerChar)
		{
			_playerCharacter = playerChar;
			PlayerPosition = playerChar.GlobalPosition;
		}
		else
		{
			throw new InvalidOperationException("Player node not found or script is missing 'player' group tag.");
		}
		
		_animatedSprite2D.Play("idle");
		
		// Connect signals
		AreaEntered += _on_area_entered;
		_attackArea.AreaEntered += _on_attack_area_area_entered;
	}

	// --- Main Logic Loop ---
	public override void _Process(double delta)
	{
		float fDelta = (float)delta;
		
		// 1. If the Enemy is Dead, Upgrading, Hurt, or HEALING, return immediately.
		if (Dead || _isUpgrading || _isHurt || _isHealing) 
		{
			return;
		}
		
		// 2. If the Player is Dead, the Enemy should stop and play idle.
		if (_playerCharacter.CurrentState == PlayerState.Dead)
		{
			IsAttacking = false;
			_animatedSprite2D.SpeedScale = 1.0f;
			_animatedSprite2D.Play("idle");
			return;
		}
		
		// Ensure standard animation speed during normal actions
		_animatedSprite2D.SpeedScale = 1.0f;
		
		PlayerPosition = _playerCharacter.GlobalPosition;
		float distanceToPlayer = Mathf.Abs(GlobalPosition.X - PlayerPosition.X);
		
		if (!IsAttacking && distanceToPlayer <= AttackRange)
		{
			StartAttack();
		}
			
		if (!IsAttacking)
		{
			ChasePlayer(fDelta);
		}
	}

	private void ChasePlayer(float delta)
	{
		if (PlayerPosition != Vector2.Zero)
		{
			float directionX = (PlayerPosition.X - GlobalPosition.X);
			if (Mathf.Abs(directionX) > 0.1f)
			{
				var direction = new Vector2(Mathf.Sign(directionX), 0);
				var velocity = direction * Speed * delta;
				GlobalPosition += velocity;
				
				_animatedSprite2D.Play("run");
				
				// Flip the sprite and the attack area to face the direction of movement
				bool flipH = direction.X < 0;
				_animatedSprite2D.FlipH = flipH;
				_attackArea.Scale = new Vector2(flipH ? -1 : 1, _attackArea.Scale.Y);
			}
			else
			{
				_animatedSprite2D.Play("idle");
			}
		}
		else
		{
			_animatedSprite2D.Play("idle");
		}
	}

	// --------------------------------------------------------------------------------
	// 						ATTACK SYNCHRONIZATION
	// --------------------------------------------------------------------------------

	/// <summary>
	/// Enables the enemy's attack hitbox. Must be called via Method Call Track in AnimationPlayer.
	/// </summary>
	public void EnableAttackHitbox()
	{
		_attackCollisionShape.Disabled = false;
	}

	/// <summary>
	/// Disables the enemy's attack hitbox. Must be called via Method Call Track in AnimationPlayer.
	/// </summary>
	public void DisableAttackHitbox()
	{
		_attackCollisionShape.Disabled = true;
	}

	private void StartAttack()
	{
		if (_playerCharacter.CurrentState == PlayerState.Dead || _isUpgrading || _isHurt || _isHealing) 
		{
			return;
		}
		
		IsAttacking = true;
		_damageDealt = false; // Reset damage flag at the start of the enemy's attack
		
		_attackCounter++;
		string animToPlay = "attack";
		
		// Check for Bomb Attack Threshold
		if (_attackCounter > BOMB_ATTACK_THRESHOLD)
		{
			// This is the bomb attack
			animToPlay = "bomb"; 
			_currentAttackDamage = BOMB_DAMAGE;
			_attackCounter = 0; // Reset counter
			GD.Print("Executing BOMB Attack!");
		}
		else
		{
			// Normal attack: uses the potentially upgraded 'Damage' value
			_currentAttackDamage = Damage;
			GD.Print($"Executing Normal Attack ({_attackCounter}/{BOMB_ATTACK_THRESHOLD}) - Damage: {Damage}");
		}
		
		// Play the selected animation using AnimationPlayer (for signal tracking)
		_animationPlayer.Play(animToPlay);
		_animationPlayer.AnimationFinished += OnAttackAnimationFinished;
	}
	
	private void OnAttackAnimationFinished(StringName animName)
	{
		_animationPlayer.AnimationFinished -= OnAttackAnimationFinished;
		
		DisableAttackHitbox();
		IsAttacking = false;
		
		// If the player died during the attack, the enemy should go to idle.
		if (_playerCharacter.CurrentState == PlayerState.Dead)
		{
			_animatedSprite2D.Play("idle");
		}
	}

	// --------------------------------------------------------------------------------
	// 						UPGRADE LOGIC (50% Health)
	// --------------------------------------------------------------------------------

	private void StartUpgrade()
	{
		GD.Print("Enemy health reached 50! Starting upgrade...");
		_isUpgraded = true; // Mark as done so it doesn't trigger again
		_isUpgrading = true; // Stop movement/attack
		IsAttacking = false; // Stop current attack logic
		
		// Play the upgrade animation (using AnimationPlayer)
		_animationPlayer.Play("upgrade"); 
		_animationPlayer.AnimationFinished += OnUpgradeAnimationFinished;

		// Disable main collision to prevent being hit during the upgrade.
		_collisionShape2D.CallDeferred(CollisionShape2D.MethodName.SetDisabled, true);
	}
	
	private void OnUpgradeAnimationFinished(StringName animName)
	{
		_animationPlayer.AnimationFinished -= OnUpgradeAnimationFinished;
		
		// Increase base attack damage to 10
		Damage = UPGRADED_DAMAGE; 
		_currentAttackDamage = UPGRADED_DAMAGE;
		
		// Resume normal state
		_isUpgrading = false;
		_collisionShape2D.CallDeferred(CollisionShape2D.MethodName.SetDisabled, false); // Re-enable collision
		_animatedSprite2D.Play("idle");
		
		GD.Print($"Enemy upgraded! New normal damage is: {Damage}");
	}

	// --------------------------------------------------------------------------------
	// 						HEAL LOGIC (20% Health - One Time)
	// --------------------------------------------------------------------------------
	
	private void StartHeal()
	{
		GD.Print("Enemy health is critical! Starting heal...");
		
		// Mark the heal as used immediately so it won't trigger again
		_healUsed = true; // <-- Flag to prevent subsequent heals
		
		// Stop all actions and disable collision to prevent further damage
		_isHealing = true;
		IsAttacking = false;
		// Disable main collision to prevent taking damage while healing
		_collisionShape2D.CallDeferred(CollisionShape2D.MethodName.SetDisabled, true);
		
		// Play the healing animation using AnimatedSprite2D
		_animatedSprite2D.Play("heal");
		// Connect the AnimatedSprite2D signal
		_animatedSprite2D.AnimationFinished += OnHealAnimationFinished_AnimatedSprite;
	}

	/// <summary>
	/// Handles the end of the heal animation, connected to AnimatedSprite2D.AnimationFinished.
	/// </summary>
	private void OnHealAnimationFinished_AnimatedSprite()
	{
		// Disconnect the AnimatedSprite2D signal
		_animatedSprite2D.AnimationFinished -= OnHealAnimationFinished_AnimatedSprite;
		
		// Calculate the target health (50% of MaxHealth)
		int healTargetHealth = (int)(MaxHealth * HEAL_TARGET_PERCENT);
		
		// Apply the healing up to the target health (50%)
		CurrentHealth = healTargetHealth;
		
		GD.Print($"Enemy finished healing. Health restored to: {CurrentHealth}");
		
		UpdateHealthBar();
		
		// Resume normal state: movement and damage-taking re-enabled
		_isHealing = false;
		_collisionShape2D.CallDeferred(CollisionShape2D.MethodName.SetDisabled, false); // Re-enable collision
		_animatedSprite2D.Play("idle");
	}
	
	// --------------------------------------------------------------------------------
	// 						HIT/HURT LOGIC (FIXED)
	// --------------------------------------------------------------------------------

	private void StartHitAnimation()
	{
		// Interrupt any current actions
		IsAttacking = false;
		_isHurt = true; // Block movement in _Process
		
		// Play the "hit" animation.
		_animatedSprite2D.Play("hit"); 
		
		_animatedSprite2D.AnimationFinished += OnHitAnimationFinished;
	}

	private void OnHitAnimationFinished()
	{
		_animatedSprite2D.AnimationFinished -= OnHitAnimationFinished;
		_isHurt = false; // Allow movement/attack again
		
		// Resume default animation (run/idle will be handled by _Process logic)
		_animatedSprite2D.Play("idle"); 
	}

	// --------------------------------------------------------------------------------
	// 						COMBAT CORE LOGIC
	// --------------------------------------------------------------------------------

	public void TakeDamage(int damageAmount)
	{
		// Cannot take damage during upgrade or heal
		if (Dead || _isUpgrading || _isHealing) return; 

		CurrentHealth = Mathf.Max(0, CurrentHealth - damageAmount); 
		GD.Print($"Enemy took {damageAmount} damage. Health remaining: {CurrentHealth}");

		UpdateHealthBar();
		
		int healThreshold = (int)(MaxHealth * HEAL_THRESHOLD_PERCENT);

		// 1. CRITICAL HEALTH CHECK (HEAL)
		// If health is at or below 20%, we haven't died, AND the heal has NOT been used.
		if (CurrentHealth > 0 && CurrentHealth <= healThreshold && !_healUsed) // <-- CRITICAL CHECK
		{
			// Take damage first, then start the heal process
			StartHeal();
			return; // Exit after starting heal
		}

		// 2. UPGRADE CHECK (LOW HEALTH)
		// If health is below 50% but above the heal threshold, and not yet upgraded
		if (CurrentHealth > healThreshold && CurrentHealth <= UPGRADE_HEALTH_THRESHOLD && !_isUpgraded)
		{
			// Take damage first, then start the upgrade process
			StartUpgrade();
			return; // Exit after starting upgrade
		}
		
		if (CurrentHealth <= 0)
		{
			Die();
		}
		else // Only play the hit animation if the enemy survives the hit and didn't start a special action
		{
			StartHitAnimation();
		}
	}
	
	/// <summary>
	/// Returns the damage amount set for the current attack cycle (either normal or bomb damage).
	/// </summary>
	public int GetAttackDamage()
	{
		return _currentAttackDamage;
	}
	
	private void UpdateHealthBar()
	{
		_healthBar.Value = Mathf.Lerp(_healthBar.Value, CurrentHealth, 0.5);
	}

	/// <summary>
	/// Handles the enemy's death sequence. 
	/// ***MODIFIED: Now reliably finds the Level1 node to trigger the victory, saving progress, and loading the proper Victory UI.***
	/// </summary>
	// Enemy.cs - MODIFIED Die() METHOD

private void Die()
{
	if (Dead) return;
	
	Dead = true;
	
	_healthBar.Value = 0;
	
	// Set the speed scale to slow down the 'dead' animation
	_animatedSprite2D.SpeedScale = 0.5f;
	_animatedSprite2D.Play("dead");
	_animatedSprite2D.AnimationFinished += OnDeadAnimationFinished;
	
	_collisionShape2D.CallDeferred(CollisionShape2D.MethodName.SetDisabled, true);
	
	GD.Print("Enemy has died. Notifying Level1 for victory and progress saving.");

	// --- CRITICAL FIX: Use the 'Owner' property, which is stable. ---
	if (Owner is Level1 levelNode) // <-- THIS LINE IS THE FIX
	{
		// This calls the function that saves progress and loads the VictoryScreen overlay.
		levelNode.OnPlayerWins();
	}
	else
	{
		GD.PrintErr("FATAL ERROR: Could not find the Level1 script attached to the current scene root!");
	}
}
	
	// --- Collision Logic (Enemy is hit by Player) ---
	public void _on_area_entered(Area2D area)
	{
		// Prevent taking damage during upgrade, heal, or while already hurt
		if (area.IsInGroup("punch") && Dead == false && _isUpgrading == false && _isHealing == false && _isHurt == false) 
		{
			if (area.Owner is CharacterBody2D playerNode)
			{
				if (playerNode.HasMethod("GetAttackDamage"))
				{
					// Passes 'true' to ensure the Player's internal flag marks this hit as dealt.
					int playerDamage = playerNode.Call("GetAttackDamage", true).AsInt32();
					if (playerDamage > 0)
					{
						// Damage is now applied here, which triggers the StartHitAnimation inside TakeDamage()
						TakeDamage(playerDamage);
					}
				}
				else
				{
					const int PlayerDamageFallback = 10; 
					TakeDamage(PlayerDamageFallback);
				}
			}
			else
			{
				const int PlayerDamageFallback = 10; 
					TakeDamage(PlayerDamageFallback);
			}
		}
	}

	// --- Collision Logic (Enemy hits player) ---
	public void _on_attack_area_area_entered(Area2D area)
	{
		// Use _damageDealt flag to ensure the enemy only hits the player once per attack animation.
		if (area.IsInGroup("player") && !_damageDealt) 
		{
			// GetAttackDamage() returns the dynamically set damage (5, 10, or 15)
			int damageToDeal = GetAttackDamage();
			_playerCharacter.TakeDamage(damageToDeal);
			_damageDealt = true; // Prevents subsequent hits until the next StartAttack()
			// Log the actual damage applied and the current base Damage value for confirmation
			GD.Print($"Enemy HIT Player for {damageToDeal} damage. (Base Damage: {Damage})");
		}
	}

	private void OnDeadAnimationFinished()
	{
		_animatedSprite2D.AnimationFinished -= OnDeadAnimationFinished;
		QueueFree();
	}
}
