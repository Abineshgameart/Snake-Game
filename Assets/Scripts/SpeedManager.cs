using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Centralized snake speed management.
    /// Speed is measured in cells per second and increases smoothly with elapsed play time
    /// (accruing Time Speed Increment over each Time Interval) and by a fixed step whenever
    /// food is collected, always clamped to the configured maximum speed.
    /// </summary>
    public class SpeedManager : MonoBehaviour
    {
        [Header("Speed Limits (cells per second)")]
        [SerializeField, Tooltip("Movement speed when gameplay begins. Lower is easier.")]
        [Min(0.1f)] private float startingSpeed = 3.5f;

        [SerializeField, Tooltip("Hard speed limit. Progression never increases speed beyond this value.")]
        [Min(0.1f)] private float maximumSpeed = 9f;

        [Header("Progression")]
        [SerializeField, Tooltip("Additional speed gained immediately for each food collected (cells per second).")]
        [Min(0f)] private float foodSpeedIncrement = 0.35f;

        [SerializeField, Tooltip("Length in seconds of one time-based progression interval.")]
        [Min(0.1f)] private float timeInterval = 5f;

        [SerializeField, Tooltip("Speed gained per completed time interval (cells per second), accrued smoothly across the interval.")]
        [Min(0f)] private float timeSpeedIncrement = 0.25f;

        private bool progressionActive;
        private float elapsedSeconds;
        private int foodsCollected;

        public float StartingSpeed => startingSpeed;
        public float MaximumSpeed => maximumSpeed;
        public float FoodSpeedIncrement => foodSpeedIncrement;
        public float TimeInterval => timeInterval;
        public float TimeSpeedIncrement => timeSpeedIncrement;

        public float ElapsedSeconds => elapsedSeconds;
        public int FoodsCollected => foodsCollected;
        public bool IsProgressing => progressionActive;
        public bool IsAtMaximumSpeed => CurrentSpeed >= maximumSpeed - 0.0001f;

        /// <summary>Current movement speed in cells per second.</summary>
        public float CurrentSpeed
        {
            get
            {
                float safeMaximum = Mathf.Max(0.1f, maximumSpeed);
                float safeStarting = Mathf.Clamp(startingSpeed, 0.1f, safeMaximum);
                float safeInterval = Mathf.Max(0.0001f, timeInterval);
                float timeBonus = (elapsedSeconds / safeInterval) * Mathf.Max(0f, timeSpeedIncrement);
                float foodBonus = foodsCollected * Mathf.Max(0f, foodSpeedIncrement);
                return Mathf.Min(safeMaximum, safeStarting + timeBonus + foodBonus);
            }
        }

        /// <summary>Delay between movement ticks derived from the current speed.</summary>
        public float CurrentMoveInterval => 1f / Mathf.Max(0.05f, CurrentSpeed);

        private void Update()
        {
            if (!progressionActive)
            {
                return;
            }

            AdvanceTime(Time.deltaTime);
        }

        /// <summary>Starts a fresh run: resets progression and begins advancing with game time.</summary>
        public void BeginProgression()
        {
            elapsedSeconds = 0f;
            foodsCollected = 0;
            progressionActive = true;
        }

        /// <summary>Stops time-based progression (for example on Game Over) without losing current values.</summary>
        public void StopProgression()
        {
            progressionActive = false;
        }

        /// <summary>Resets all progression back to the starting speed and stops it.</summary>
        public void ResetProgression()
        {
            elapsedSeconds = 0f;
            foodsCollected = 0;
            progressionActive = false;
        }

        /// <summary>Advances time-based progression while active. Does nothing once maximum speed is reached.</summary>
        public void AdvanceTime(float deltaSeconds)
        {
            if (!progressionActive || deltaSeconds <= 0f || IsAtMaximumSpeed)
            {
                return;
            }

            elapsedSeconds += deltaSeconds;
        }

        /// <summary>Adds the per-food speed contribution. Ignored while progression is not active.</summary>
        public void RegisterFoodCollected()
        {
            if (!progressionActive)
            {
                return;
            }

            foodsCollected++;
        }

        private void OnValidate()
        {
            startingSpeed = Mathf.Max(0.1f, startingSpeed);
            maximumSpeed = Mathf.Max(startingSpeed, maximumSpeed);
            foodSpeedIncrement = Mathf.Max(0f, foodSpeedIncrement);
            timeSpeedIncrement = Mathf.Max(0f, timeSpeedIncrement);
            timeInterval = Mathf.Max(0.1f, timeInterval);
        }
    }
}
