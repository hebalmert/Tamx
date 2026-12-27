using Tamx.Domain.Entities;

namespace Tamx.Domain.EntitiesGen;

public class Register
{
    public Guid RegisterId { get; set; }

    public int WorkOrders { get; set; }

    public int Invoices { get; set; }

    public int AccountsReceivable { get; set; }

    public int ClientPayments { get; set; }

    public int TechnicianPayments { get; set; }

    public int Transfers { get; set; }

    public int StockRemovals { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
}
