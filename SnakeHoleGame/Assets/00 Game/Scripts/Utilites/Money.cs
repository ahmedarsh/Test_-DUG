using UnityEngine;

namespace Utilities
{
    [System.Serializable]
    public class Money
    {
        public double value;

        public Money()
        {
            value = 0;
        }

        public Money(double moneyValue)
        {
            value = moneyValue;
        }

        public static Money operator *(Money a, float b)
        {
            var m = new Money {value = a.value * b};
            return m;
        }

        public static bool operator >(Money a, Money b)
        {
            return a.value > b.value;
        }

        public static bool Greater(Money a, Money b)
        {
            return a.value > b.value;
        }

        public static bool Less(Money a, Money b)
        {
            return a.value < b.value;
        }

        public static bool operator <(Money a, Money b)
        {
            return a.value < b.value;
        }

        public void ResetMoney()
        {
            value = 0;
        }

        public static Money operator +(Money a, Money b)
        {
            return new Money(a.value + b.value);
        }

        public static Money Add(Money a, Money b)
        {
            return new Money(a.value + b.value);
        }

        public static Money Multiply(Money a, Money b)
        {
            return new Money(a.value * b.value);
        }

        public static Money Multiply(Money a, double value)
        {
            var m = new Money(a.value * value);
            return m;
        }

        public static Money Division(Money a, double value)
        {
            return new Money(a.value / value);
        }

        //for getting percentage
        public static float Division(Money a, Money b)
        {
            return (float) (a.value / b.value);
        }

        public static Money Simple_Add(Money a, Money b)
        {
            var m = new Money(a.value + b.value);
            return m;
        }

        public static Money operator -(Money a, Money b)
        {
            return new Money(a.value - b.value);
        }

        public static bool CanMinus(Money m1, Money m2)
        {
            return m1.value >= m2.value;
        }

        public override string ToString()
        {
            return ConvertToString();
        }

        public string ConvertToString()
        {
            if (value >= 1000 && value < 1000000)
            {
                return (value / 1000.0).ToString("F1") + "K";
            }

            if (value >= 1000000 && value < 1000000000)
            {
                return (value / 1000000.0).ToString("F1") + "M";
            }

            if (value >= 1000000000)
            {
                return (value / 1000000000.0).ToString("F1") + "B";
            }

            return value.ToString("0");
        }

        public int ToInt()
        {
            return (int) value;
        }

        public double ToDouble()
        {
            return value;
        }
        
        public float ToFloat()
        {
            return (float) value;
        }
    }
}