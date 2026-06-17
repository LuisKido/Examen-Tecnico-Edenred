using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit;

namespace Helpdesk.Tests.Integration;

/// <summary>
/// Pruebas de integración extremo a extremo sobre la API real (HTTP → EF InMemory).
/// </summary>
public class TicketsApiTests : IClassFixture<HelpdeskApiFactory>
{
    private readonly HttpClient _client;

    public TicketsApiTests(HelpdeskApiFactory factory)
    {
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-User", "tester@corp.com");
    }

    private static StringContent Json(string body) =>
        new(body, Encoding.UTF8, "application/json");

    [Fact]
    public async Task Get_ReturnsSeededTickets()
    {
        var response = await _client.GetAsync("/api/tickets?page=1&pageSize=50");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonNode>();
        body!["totalItems"]!.GetValue<int>().Should().BeGreaterThanOrEqualTo(3);
        body["items"]!.AsArray().Should().NotBeEmpty();
    }

    [Fact]
    public async Task Post_ValidTicket_Returns201_AndPersists()
    {
        var response = await _client.PostAsync("/api/tickets", Json(
            """{"title":"Falla en VPN corporativa","description":"La VPN se desconecta cada pocos minutos al trabajar remoto.","priority":"High"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<JsonNode>();
        var id = created!["id"]!.GetValue<string>();
        created["status"]!.GetValue<string>().Should().Be("Open");
        created["createdBy"]!.GetValue<string>().Should().Be("tester@corp.com");

        var getById = await _client.GetAsync($"/api/tickets/{id}");
        getById.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Post_InvalidTitle_Returns400_WithErrors()
    {
        var response = await _client.PostAsync("/api/tickets", Json(
            """{"title":"ab","description":"corto","priority":"Low"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var error = await response.Content.ReadFromJsonAsync<JsonNode>();
        error!["errors"].Should().NotBeNull();
    }

    [Fact]
    public async Task Patch_InvalidStatusTransition_Returns409()
    {
        // Crea un ticket (queda Open) ...
        var create = await _client.PostAsync("/api/tickets", Json(
            """{"title":"Impresora atascada","description":"La impresora del piso 2 atasca el papel constantemente.","priority":"Medium"}"""));
        var id = (await create.Content.ReadFromJsonAsync<JsonNode>())!["id"]!.GetValue<string>();

        // ... Open → Resolved no es válido.
        var patch = await _client.PatchAsync($"/api/tickets/{id}/status", Json("""{"status":"Resolved"}"""));

        patch.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Patch_ValidStatusTransition_Returns200()
    {
        var create = await _client.PostAsync("/api/tickets", Json(
            """{"title":"Correo no sincroniza","description":"El cliente de correo no recibe mensajes nuevos desde hoy.","priority":"High"}"""));
        var id = (await create.Content.ReadFromJsonAsync<JsonNode>())!["id"]!.GetValue<string>();

        var patch = await _client.PatchAsync($"/api/tickets/{id}/status", Json("""{"status":"InProgress"}"""));
        patch.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await patch.Content.ReadFromJsonAsync<JsonNode>();
        updated!["status"]!.GetValue<string>().Should().Be("InProgress");
    }

    [Fact]
    public async Task Get_NonExistentTicket_Returns404()
    {
        var response = await _client.GetAsync($"/api/tickets/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddComment_ThenListComments_ReturnsIt()
    {
        var create = await _client.PostAsync("/api/tickets", Json(
            """{"title":"Pantalla parpadea","description":"El monitor parpadea de forma intermitente al encender el equipo.","priority":"Low"}"""));
        var id = (await create.Content.ReadFromJsonAsync<JsonNode>())!["id"]!.GetValue<string>();

        var addComment = await _client.PostAsync($"/api/tickets/{id}/comments", Json(
            """{"text":"Se solicita reemplazo del cable de video."}"""));
        addComment.StatusCode.Should().Be(HttpStatusCode.Created);

        var list = await _client.GetFromJsonAsync<JsonNode>($"/api/tickets/{id}/comments");
        list!.AsArray().Should().ContainSingle();
        list.AsArray()[0]!["createdBy"]!.GetValue<string>().Should().Be("tester@corp.com");
    }
}
