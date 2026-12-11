using System.Net.Http.Json;
using EWallet.ViewModels;

namespace EWallet.Services;

public class PythonAgentClient
{
    private readonly HttpClient _httpClient;

    public PythonAgentClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PythonAnalysisResponse?> AnalyzeAsync(
        PythonAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "/analyze", request, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<PythonAnalysisResponse>(
            cancellationToken: cancellationToken);
    }
}
