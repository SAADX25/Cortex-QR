using System;
using CortexQR.Services.Interfaces;
using QRCoder;

namespace CortexQR.Services.Qr;

public sealed class QrPayloadBuilder : IQrPayloadBuilder
{
    public string BuildTextOrUrl(string text)
    {
        string trimmed = (text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return string.Empty;

        return IsLikelyUrl(trimmed)
            ? new PayloadGenerator.Url(trimmed).ToString()
            : trimmed;
    }

    public string BuildWifi(string ssid, string password, string authMode, bool isHidden)
    {
        string trimmedSsid = (ssid ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedSsid))
            return string.Empty;

        var authentication = authMode switch
        {
            "WEP" => PayloadGenerator.WiFi.Authentication.WEP,
            "WPA2" => PayloadGenerator.WiFi.Authentication.WPA2,
            "No Password" => PayloadGenerator.WiFi.Authentication.nopass,
            _ => PayloadGenerator.WiFi.Authentication.WPA
        };

        string effectivePassword = authentication == PayloadGenerator.WiFi.Authentication.nopass
            ? string.Empty
            : (password ?? string.Empty);

        return new PayloadGenerator.WiFi(trimmedSsid, effectivePassword, authentication, isHidden, false).ToString();
    }

    public string BuildVCard(string fullName, string phone, string email, string company, string website = "")
    {
        string name = (fullName ?? string.Empty).Trim();
        string tel = (phone ?? string.Empty).Trim();
        string mail = (email ?? string.Empty).Trim();
        string org = (company ?? string.Empty).Trim();
        string web = (website ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name) &&
            string.IsNullOrWhiteSpace(tel) &&
            string.IsNullOrWhiteSpace(mail) &&
            string.IsNullOrWhiteSpace(org) &&
            string.IsNullOrWhiteSpace(web))
        {
            return string.Empty;
        }

        (string firstName, string lastName) = SplitFullName(name);

        return new PayloadGenerator.ContactData(
            outputType: PayloadGenerator.ContactData.ContactOutputType.VCard3,
            firstname: firstName,
            lastname: lastName,
            nickname: name,
            phone: tel,
            mobilePhone: null,
            workPhone: null,
            email: mail,
            birthday: null,
            website: web,
            street: null,
            houseNumber: null,
            city: null,
            zipCode: null,
            country: null,
            note: null,
            stateRegion: null,
            addressOrder: PayloadGenerator.ContactData.AddressOrder.Default,
            org: org,
            orgTitle: null,
            addressType: PayloadGenerator.ContactData.AddressType.WorkPreferred).ToString();
    }

    public string BuildEmail(string recipient, string subject, string body)
    {
        string mail = (recipient ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(mail))
            return string.Empty;

        return new PayloadGenerator.Mail(mail, (subject ?? string.Empty).Trim(), (body ?? string.Empty).Trim()).ToString();
    }

    public string BuildPhone(string phoneNumber)
    {
        string phone = (phoneNumber ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        return new PayloadGenerator.PhoneNumber(phone).ToString();
    }

    private static bool IsLikelyUrl(string text)
    {
        if (Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return true;
        }

        return text.Contains('.') && !text.Contains(' ') && !text.Contains('\n') && !text.Contains('\r');
    }

    private static (string FirstName, string LastName) SplitFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return (string.Empty, string.Empty);

        int lastSpaceIndex = fullName.LastIndexOf(' ');
        if (lastSpaceIndex <= 0 || lastSpaceIndex == fullName.Length - 1)
            return (fullName, string.Empty);

        return (
            fullName[..lastSpaceIndex].Trim(),
            fullName[(lastSpaceIndex + 1)..].Trim());
    }
}
