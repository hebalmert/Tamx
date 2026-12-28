using Tamx.DomainLogic.EnumTypes;

namespace Tamx.AppService.ImplementPayroll;

//Fechas y montos de cada periodo de pago
public static class PayrollCalendar
{
    public static (DateTime Start, DateTime End, int Number) Period(PayrollFrequency frequency, DayOfWeek payDay, DateTime date)
    {
        DateTime day = date.Date;
        DateTime monthStart = new(day.Year, day.Month, 1);
        DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);

        if (frequency == PayrollFrequency.Weekly)
        {
            //La semana termina el dia de pago y pertenece al mes de ese dia
            DateTime payDate = day.AddDays(((int)payDay - (int)day.DayOfWeek + 7) % 7);
            return (payDate.AddDays(-6), payDate, (payDate.Day - 1) / 7 + 1);
        }

        if (frequency == PayrollFrequency.Biweekly)
        {
            return day.Day <= 15
                ? (monthStart, monthStart.AddDays(14), 1)
                : (monthStart.AddDays(15), monthEnd, 2);
        }

        return (monthStart, monthEnd, day.Month);
    }

    //El sueldo se guarda por mes
    public static decimal Amount(PayrollFrequency frequency, decimal monthlySalary, DateTime end, int number)
    {
        if (frequency == PayrollFrequency.Weekly)
        {
            //Se divide entre los dias de pago del mes (4 o 5); el ultimo cuadra los centavos
            int firstPayDay = (end.Day - 1) % 7 + 1;
            int payments = (DateTime.DaysInMonth(end.Year, end.Month) - firstPayDay) / 7 + 1;
            decimal week = decimal.Round(monthlySalary / payments, 2);

            return number < payments ? week : monthlySalary - week * (payments - 1);
        }

        if (frequency == PayrollFrequency.Biweekly)
        {
            //Las dos quincenas suman exactamente el sueldo
            decimal half = decimal.Round(monthlySalary / 2, 2);
            return number == 1 ? half : monthlySalary - half;
        }

        return monthlySalary;
    }
}
