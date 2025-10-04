using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    public static class BuildingManager
    {
        private static readonly List<Building> buildings = new List<Building>();

        public static void RegisterBuilding(Building b)
        {
            if (b == null) return;
            if (!buildings.Contains(b)) buildings.Add(b);
        }

        public static void UnregisterBuilding(Building b)
        {
            if (b == null) return;
            buildings.Remove(b);
        }

        public static int GetBuildingCount(Building.BuildingType type, GameEntity.Owner owner)
        {
            int count = 0;
            foreach (var b in buildings)
            {
                if (b == null) continue;
                if (b.buildingType == type && b.owner == owner) count++;
            }
            return count;
        }

        public static IEnumerable<Building> GetAll() => buildings;
    }
}

