namespace Tamx.DomainLogic.AppResponses;

//Como esta parado el usuario frente a la verificacion en dos pasos.
public class TwoFactorStatusDTO
{
    public bool Enabled { get; set; }

    //Cuantos codigos de respaldo le quedan sin usar. Cuando llega a cero conviene
    //generar otros: son la unica salida si pierde el telefono.
    public int RecoveryCodesLeft { get; set; }
}
