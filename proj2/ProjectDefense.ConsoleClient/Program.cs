using System.Net.Http.Json;
using System.Text;
using ProjectDefense.Core.DTOs;

Console.OutputEncoding = Encoding.UTF8;

var baseAddress = args.Length > 0 ? args[0] : "https://localhost:7125";

using var client = new HttpClient
{
    BaseAddress = new Uri(baseAddress)
};

Console.WriteLine($"ProjectDefense – klient konsolowy API ({baseAddress})");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Lista sal laboratoryjnych");
    Console.WriteLine("2. Lista wolnych terminów");
    Console.WriteLine("3. Zarezerwuj termin");
    Console.WriteLine("0. Wyjście");
    Console.Write("Wybierz opcję: ");

    var choice = Console.ReadLine()?.Trim();
    try
    {
        switch (choice)
        {
            case "1":
                await ShowRoomsAsync(client);
                break;
            case "2":
                await ShowAvailableSlotsAsync(client);
                break;
            case "3":
                await BookSlotAsync(client);
                break;
            case "0":
            case null:
                return;
            default:
                Console.WriteLine("Nieznana opcja.");
                break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Błąd komunikacji sieciowej z serwerem API: {ex.Message}");
    }
}

static async Task ShowRoomsAsync(HttpClient client)
{
    var rooms = await client.GetFromJsonAsync<List<RoomDto>>("/api/rooms");
    if (rooms is not { Count: > 0 })
    {
        Console.WriteLine("Brak sal w systemie.");
        return;
    }

    Console.WriteLine();
    Console.WriteLine($"{"ID",-5}| {"Numer",-8}| {"Nazwa",-35}| {"Stanowiska",10}");
    Console.WriteLine(new string('-', 65));
    foreach (var r in rooms)
    {
        Console.WriteLine($"{r.Id,-5}| {r.RoomNumber,-8}| {r.Name,-35}| {r.Capacity,10}");
    }
}

static async Task ShowAvailableSlotsAsync(HttpClient client)
{
    Console.Write("ID sali (Enter = wszystkie): ");
    var roomInput = Console.ReadLine()?.Trim();
    var url = int.TryParse(roomInput, out var roomId)
        ? $"/api/slots/available?roomId={roomId}"
        : "/api/slots/available";

    var slots = await client.GetFromJsonAsync<List<AvailableSlotDto>>(url);
    if (slots is not { Count: > 0 })
    {
        Console.WriteLine("Brak wolnych terminów obron.");
        return;
    }

    Console.WriteLine();
    Console.WriteLine($"{"ID",-6}| {"Sala",-30}| {"Termin",-25}| {"Prowadzący",-25}");
    Console.WriteLine(new string('-', 92));
    foreach (var s in slots)
    {
        var term = $"{s.StartTime:dd.MM.yyyy HH:mm} - {s.EndTime:HH:mm}";
        Console.WriteLine($"{s.SlotId,-6}| {s.RoomName,-30}| {term,-25}| {s.LecturerName,-25}");
    }
}

static async Task BookSlotAsync(HttpClient client)
{
    Console.Write("Adres e-mail studenta: ");
    var email = Console.ReadLine()?.Trim() ?? string.Empty;

    Console.Write("ID slotu: ");
    if (!int.TryParse(Console.ReadLine(), out var slotId))
    {
        Console.WriteLine("Nieprawidłowy identyfikator slotu.");
        return;
    }

    var bookingRequest = new BookSlotRequestDto(SlotId: slotId, StudentEmail: email);
    HttpResponseMessage response = await client.PostAsJsonAsync($"/api/slots/{bookingRequest.SlotId}/book", bookingRequest);

    if (response.IsSuccessStatusCode)
    {
        Console.WriteLine("Rezerwacja zakończona sukcesem!");
    }
    else
    {
        string errorPayload = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"Błąd rezerwacji ({(int)response.StatusCode}): {errorPayload}");
    }
}
