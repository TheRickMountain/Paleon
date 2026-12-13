using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

namespace Technolithic
{
    // How fast creatures walk over a floor or a building, in percent of their own speed, and how the weather changes it.
    public sealed class MovementSpeed
    {
        public const int NotSetPercent = -1;

        // The keys in data are also the localization keys of the weather names.
        private static readonly (string Key, WeatherConditions Condition)[] conditionKeys =
        {
            ("rain", WeatherConditions.Rain)
        };

        public static MovementSpeed NotSet { get; } = new MovementSpeed(NotSetPercent);

        // NotSetPercent: it leaves the speed of its tile to the things under it.
        public int Percent { get; }

        private readonly WeatherModifier[] modifiers;

        public IReadOnlyList<WeatherModifier> Modifiers => modifiers;

        public bool IsSet => Percent != NotSetPercent;

        public MovementSpeed(int percent, params WeatherModifier[] modifiers)
        {
            Percent = percent;
            this.modifiers = modifiers;
        }

        public int Get(WeatherConditions weather)
        {
            return Percent + GetChange(weather);
        }

        public int GetChange(WeatherConditions weather)
        {
            int change = 0;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if ((modifiers[i].Condition & weather) != 0)
                    change += modifiers[i].Change;
            }

            return change;
        }

        // The fastest it gets in any weather.
        public int GetFastest()
        {
            if (IsSet == false)
                return NotSetPercent;

            int fastest = Percent;

            for (int i = 0; i < modifiers.Length; i++)
                fastest += Math.Max(0, modifiers[i].Change);

            return fastest;
        }

        // speed: the "movementSpeed" value; modifiers: the optional "movementSpeedModifiers" object, e.g. { "rain": -10 }.
        public static MovementSpeed Parse(JToken speed, JToken modifiers, string source)
        {
            if (speed.IsNullOrEmpty())
                throw new InvalidDataException($"{source}: movementSpeed is missing");

            int percent = speed.Value<int>();

            if (modifiers.IsNullOrEmpty())
                return new MovementSpeed(percent);

            if (percent == NotSetPercent)
                throw new InvalidDataException($"{source}: movementSpeedModifiers need a movementSpeed");

            List<WeatherModifier> parsed = new List<WeatherModifier>();

            foreach (JProperty property in ((JObject)modifiers).Properties())
            {
                if (TryParseCondition(property.Name, out WeatherConditions condition) == false)
                    throw new InvalidDataException($"{source}: unknown weather \"{property.Name}\" in movementSpeedModifiers");

                parsed.Add(new WeatherModifier(condition, property.Value.Value<int>()));
            }

            return new MovementSpeed(percent, parsed.ToArray());
        }

        public static bool TryParseCondition(string key, out WeatherConditions condition)
        {
            foreach (var (conditionKey, keyCondition) in conditionKeys)
            {
                if (conditionKey == key)
                {
                    condition = keyCondition;
                    return true;
                }
            }

            condition = WeatherConditions.None;
            return false;
        }

        public static string GetConditionKey(WeatherConditions condition)
        {
            foreach (var (conditionKey, keyCondition) in conditionKeys)
            {
                if (keyCondition == condition)
                    return conditionKey;
            }

            throw new ArgumentException($"No key for weather {condition}");
        }
    }

    public readonly struct WeatherModifier
    {
        public WeatherConditions Condition { get; }

        // Percentage points added to the speed in this weather; below zero slows creatures down.
        public int Change { get; }

        public WeatherModifier(WeatherConditions condition, int change)
        {
            Condition = condition;
            Change = change;
        }
    }
}
