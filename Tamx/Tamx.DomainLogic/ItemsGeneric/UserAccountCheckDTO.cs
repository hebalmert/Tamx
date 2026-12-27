namespace Tamx.DomainLogic.ItemsGeneric;

//Si el usuario o el correo ya estan tomados en todo el sistema
public class UserAccountCheckDTO
{
    public bool UserNameTaken { get; set; }

    public bool EmailTaken { get; set; }
}
