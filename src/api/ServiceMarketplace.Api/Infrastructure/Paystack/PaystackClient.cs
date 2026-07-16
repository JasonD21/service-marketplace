using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ServiceMarketplace.Api.Infrastructure.Paystack;

/// <summary>
/// Thin typed client over Paystack's REST API (there is no official .NET SDK). Registered as a
/// typed <c>HttpClient</c> with the base address and Bearer secret key set at registration. Every
/// Paystack response is the envelope <c>{ status, message, data }</c>; the transport helpers unwrap
/// it and turn a non-success into a <see cref="PaystackException"/>. Domain-specific calls layer on
/// top of the generic helpers.
/// </summary>
public sealed class PaystackClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>List the banks Paystack supports for a currency (SA = ZAR) — <c>code</c> + <c>name</c>.</summary>
    public Task<IReadOnlyList<PaystackBank>> ListBanksAsync(string currency, CancellationToken ct) =>
        GetAsync<IReadOnlyList<PaystackBank>>($"/bank?currency={Uri.EscapeDataString(currency)}", ct);

    /// <summary>Resolve an account number + bank code to the account holder name (SA). Best-effort —
    /// callers should treat a <see cref="PaystackException"/> as "couldn't verify" and continue.</summary>
    public Task<PaystackResolvedAccount> ResolveAccountAsync(string accountNumber, string bankCode, CancellationToken ct) =>
        GetAsync<PaystackResolvedAccount>(
            $"/bank/resolve?account_number={Uri.EscapeDataString(accountNumber)}&bank_code={Uri.EscapeDataString(bankCode)}", ct);

    /// <summary>Create a transfer recipient (the payout target). SA bank accounts use <c>type=basa</c>.</summary>
    public Task<PaystackRecipient> CreateTransferRecipientAsync(CreateRecipientRequest request, CancellationToken ct) =>
        PostAsync<PaystackRecipient>("/transferrecipient", request, ct);

    // ── Transport ─────────────────────────────────────────────────────────────────────────────
    public async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        return await UnwrapAsync<T>(response, ct);
    }

    public async Task<T> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(path, body, Json, ct);
        return await UnwrapAsync<T>(response, ct);
    }

    private static async Task<T> UnwrapAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        PaystackEnvelope<T>? envelope;
        try
        {
            envelope = await response.Content.ReadFromJsonAsync<PaystackEnvelope<T>>(Json, ct);
        }
        catch (JsonException)
        {
            throw new PaystackException($"Unexpected non-JSON response from Paystack ({(int)response.StatusCode}).");
        }

        if (envelope is null)
            throw new PaystackException("Empty response from Paystack.");
        if (!response.IsSuccessStatusCode || !envelope.Status)
            throw new PaystackException(envelope.Message ?? $"Paystack request failed ({(int)response.StatusCode}).");
        if (envelope.Data is null)
            throw new PaystackException(envelope.Message ?? "Paystack response contained no data.");

        return envelope.Data;
    }

    private sealed record PaystackEnvelope<T>(
        [property: JsonPropertyName("status")] bool Status,
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("data")] T? Data);
}

/// <summary>A Paystack error surfaced to callers (mapped to a clean ProblemDetails at the endpoint).</summary>
public sealed class PaystackException(string message) : Exception(message);

/// <summary>A bank in Paystack's list (SA/ZAR). Only the fields we use are modelled.</summary>
public sealed record PaystackBank(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("currency")] string? Currency);

/// <summary>Account holder name resolved from an account number + bank code.</summary>
public sealed record PaystackResolvedAccount(
    [property: JsonPropertyName("account_number")] string? AccountNumber,
    [property: JsonPropertyName("account_name")] string? AccountName);

/// <summary>Body for creating a transfer recipient.</summary>
public sealed record CreateRecipientRequest(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("account_number")] string AccountNumber,
    [property: JsonPropertyName("bank_code")] string BankCode,
    [property: JsonPropertyName("currency")] string Currency);

/// <summary>Created transfer recipient — <c>recipient_code</c> is the payout target we persist.</summary>
public sealed record PaystackRecipient(
    [property: JsonPropertyName("recipient_code")] string RecipientCode,
    [property: JsonPropertyName("details")] PaystackRecipientDetails? Details);

public sealed record PaystackRecipientDetails(
    [property: JsonPropertyName("account_number")] string? AccountNumber,
    [property: JsonPropertyName("account_name")] string? AccountName,
    [property: JsonPropertyName("bank_code")] string? BankCode,
    [property: JsonPropertyName("bank_name")] string? BankName);
