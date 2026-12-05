namespace CortexQR.Services.Interfaces;

public interface IQrPayloadBuilder
{
    string BuildTextOrUrl(string text);
    string BuildWifi(string ssid, string password, string authMode, bool isHidden);
    string BuildVCard(string fullName, string phone, string email, string company, string website = "");
    string BuildEmail(string recipient, string subject, string body);
    string BuildPhone(string phoneNumber);
}
