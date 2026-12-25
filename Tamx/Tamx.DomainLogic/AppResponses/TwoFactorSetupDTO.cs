namespace Tamx.DomainLogic.AppResponses;

//Lo que necesita la pantalla para que el usuario enrole su Authenticator.
//
//La clave sale del propio Identity y NO se guarda aqui: se lee cada vez que se abre la
//pantalla y deja de servir en cuanto la verificacion queda activa.
public class TwoFactorSetupDTO
{
    //La clave en texto, en bloques de cuatro, para quien no pueda escanear el codigo
    public string ManualKey { get; set; } = string.Empty;

    //El QR ya dibujado (PNG en base64), listo para un <img src="...">
    public string QrBase64 { get; set; } = string.Empty;
}
