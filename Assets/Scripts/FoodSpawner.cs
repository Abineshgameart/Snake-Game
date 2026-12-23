using System.Collections.Generic;
using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Spawns and repositions the single food item on free grid cells.
    /// </summary>
    public class FoodSpawner : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GridManager grid;
        [SerializeField] private GameObject foodPrefab;
        [SerializeField] private Transform foodParent;

        private GameObject currentFood;

        public Vector2Int CurrentCell { get; private set; }
        public bool HasFood => currentFood != null && currentFood.activeSelf;

        public bool SpawnFood(HashSet<Vector2Int> occupied)
        {
            Vector2Int cell;
            if (!grid.TryGetRandomFreeCell(occupied, out cell))
            {
                ClearFood();
                return false;
            }

            if (currentFood == null)
            {
                currentFood = Instantiate(foodPrefab, foodParent);
                currentFood.name = "Food";
            }

            currentFood.SetActive(true);
            CurrentCell = cell;
            currentFood.transform.position = grid.GridToWorld(cell);
            return true;
        }

        public void ClearFood()
        {
            if (currentFood != null)
            {
                currentFood.SetActive(false);
            }
        }
    }
}
