using System;
using System.Collections.Generic;

namespace Rescuer.Core
{
    [Serializable]
    public class OpenMission
    {
        public string place;
        public int seed;
    }

    [Serializable]
    public class LedgerEntry
    {
        public string text;
        public int amount;
    }

    /// <summary>Everything that is written to disk. There is a single save.</summary>
    [Serializable]
    public class CareerSave
    {
        public int version = 1;
        public string operatorName;
        public int balance;
        public int shifts;
        public int seed;
        public List<string> owned = new List<string>();
        public List<OpenMission> missions = new List<OpenMission>();
        /// <summary>Newest first.</summary>
        public List<LedgerEntry> ledger = new List<LedgerEntry>();
    }

    [Serializable]
    public class CareerSpec
    {
        /// <summary>Paid for a shift in which at least one victim was marked.</summary>
        public int salary = 400;
        /// <summary>Extra per marked victim, multiplied by the risk of the place.</summary>
        public int victimBonus = 150;
        /// <summary>Cost of fetching a drone that ran out of battery.</summary>
        public int droneRecovery = 350;
        /// <summary>Extra battery for each owned place next to the mission.</summary>
        public float neighbourBattery = 0.1f;
        /// <summary>Chance of an owned place having a mission after each shift.</summary>
        public double missionChance = 0.55;
        public int ledgerLength = 6;
    }

    /// <summary>Result of a shift, as shown to the player.</summary>
    public class Payslip
    {
        public int Salary, VictimBonus, DroneRecovery;
        public int Total => Salary + VictimBonus - DroneRecovery;
    }

    /// <summary>The operator's account, places and open missions.</summary>
    public class Career
    {
        public const int MaxNameLength = 24;

        readonly CareerSpec spec;

        public CareerSave Save { get; }

        public Career(CareerSave save, CareerSpec spec = null)
        {
            Save = save;
            this.spec = spec ?? new CareerSpec();
        }

        public static Career Create(string operatorName, int seed, CareerSpec spec = null)
        {
            var career = new Career(new CareerSave { operatorName = CleanName(operatorName), seed = seed }, spec);
            career.Save.owned.Add(City.StartingPlace);
            career.RollMissions(null);
            return career;
        }

        /// <summary>Returns an empty string when the name cannot be used.</summary>
        public static string CleanName(string name)
        {
            name = (name ?? "").Trim();
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength).TrimEnd() : name;
        }

        public bool Owns(string place) => Save.owned.Contains(place);
        public OpenMission MissionAt(string place) => Save.missions.Find(m => m.place == place);

        public bool CanBuy(string place)
        {
            var found = City.Find(place);
            return found != null && !Owns(place) && Save.balance >= found.Price;
        }

        /// <summary>A new base always starts with a call waiting.</summary>
        public bool Buy(string place)
        {
            if (!CanBuy(place)) return false;
            var bought = City.Find(place);
            Pay("Base " + bought.Name, -bought.Price);
            Save.owned.Add(place);
            Save.missions.Add(new OpenMission { place = place, seed = NextSeed(new Random(Save.seed + Save.owned.Count * 7919 + Save.shifts)) });
            return true;
        }

        /// <summary>0.2 means the battery lasts 20% longer.</summary>
        public float BatteryBonus(string place)
        {
            int count = 0;
            foreach (string next in City.Neighbours(place)) if (Owns(next)) count++;
            return count * spec.neighbourBattery;
        }

        /// <summary>Pays the shift, closes the mission and brings new ones. The account never goes below zero.</summary>
        public Payslip FinishMission(string place, int marked, bool droneLost)
        {
            var found = City.Find(place);
            var slip = new Payslip
            {
                Salary = marked > 0 ? spec.salary : 0, // Otherwise landing at once would pay.
                VictimBonus = marked * spec.victimBonus * found.Risk,
            };
            Pay("Plantão " + found.Name, slip.Salary + slip.VictimBonus);
            if (droneLost)
            {
                slip.DroneRecovery = Math.Min(spec.droneRecovery, Save.balance);
                Pay("Recuperar drone", -slip.DroneRecovery);
            }
            Save.shifts++;
            RollMissions(place);
            return slip;
        }

        void RollMissions(string justPlayed)
        {
            var random = new Random(Save.seed * 31 + Save.shifts);
            Save.missions.Clear();
            foreach (string place in Save.owned)
                if (place != justPlayed && random.NextDouble() < spec.missionChance) Open(place, random);

            if (Save.missions.Count > 0) return;
            var options = Save.owned.FindAll(p => p != justPlayed || Save.owned.Count == 1);
            Open(options[random.Next(options.Count)], random);
        }

        void Open(string place, Random random) => Save.missions.Add(new OpenMission { place = place, seed = NextSeed(random) });

        static int NextSeed(Random random) => random.Next(1, 100000);

        void Pay(string text, int amount)
        {
            Save.balance += amount;
            Save.ledger.Insert(0, new LedgerEntry { text = text, amount = amount });
            if (Save.ledger.Count > spec.ledgerLength) Save.ledger.RemoveAt(Save.ledger.Count - 1);
        }
    }
}
