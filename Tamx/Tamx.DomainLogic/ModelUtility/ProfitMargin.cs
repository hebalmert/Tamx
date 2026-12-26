namespace Tamx.DomainLogic.ModelUtility;

//Porcentaje de ganancia sobre el costo (el costo incluye impuesto) y el precio unitario que sale de el
public static class ProfitMargin
{
    public static decimal? Percent(decimal cost, decimal price)
    {
        if (cost <= 0 || price <= 0) return null;

        return Math.Round((price / cost - 1) * 100, 4);
    }

    public static decimal Price(decimal cost, decimal percent)
    {
        return Math.Round(cost * (1 + percent / 100), 2);
    }
}
