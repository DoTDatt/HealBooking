using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;

public class VnPayService : IVnPayService
{
    private const string vnp_HashSecret = "OEP4RVWIHMJGDMATZGSMRQIOT1OEDL5T";
    private const string vnp_Url = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";

    public string CreatePaymentUrl(VNPayModel model)
    {
        var fields = new Dictionary<string, string>
        {
            { "vnp_Version", model.Version },
            { "vnp_Command", "pay" },
            { "vnp_TmnCode", model.TmnCode },
            { "vnp_Amount", model.Amount.ToString() },
            { "vnp_CreateDate", model.CreateDate },
            { "vnp_CurrCode", model.CurrCode },
            { "vnp_IpAddr", model.IpAddr },
            { "vnp_Locale", model.Locale },
            { "vnp_OrderInfo", model.OrderInfo },
            { "vnp_OrderType", model.OrderType },
            { "vnp_ReturnUrl", model.ReturnUrl },
            { "vnp_TxnRef", model.TxnRef }
        };

        var sorted = fields.OrderBy(k => k.Key).ToDictionary(k => k.Key, v => v.Value);
        var query = string.Join("&", sorted.Select(kv =>
            $"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}"));

        var hash = ComputeHash(query);
        sorted.Add("vnp_SecureHash", hash);
        var fullQuery = string.Join("&", sorted.Select(kv =>
            $"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}"));

        return vnp_Url + "?" + fullQuery;
    }

    private string ComputeHash(string input)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(vnp_HashSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return BitConverter.ToString(hash).Replace("-", "").ToUpper();
    }
}


