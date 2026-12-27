using System.Globalization;

namespace Rescuer.Game
{
    static class Money
    {
        static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

        public static string Format(int amount) => (amount < 0 ? "- R$ " : "R$ ") + System.Math.Abs(amount).ToString("N0", Brazil);
    }
}
