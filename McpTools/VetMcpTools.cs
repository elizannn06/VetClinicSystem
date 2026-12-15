using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Server;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.McpTools;

[McpServerToolType]
public class VetMcpTools(
    IServiceCatalogService services,
    IAvailabilityService availability,
    IPetService pets,
    IVaccinationService vaccinations,
    IAppointmentService appointments,
    IHttpContextAccessor http)
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // Kullanıcı kimliği araç parametresinden değil, doğrulanmış isteğin kimliğinden alınır
    private string UserId => http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikteki hizmetleri (id, ad, süre, ücret) listeler. Diğer araçlar için hizmetId buradan alınır.")]
    public async Task<string> HizmetleriListele() =>
        JsonSerializer.Serialize(await services.GetAllAsync(), JsonOptions);

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için boş olan hekimleri ve başlangıç saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (hizmetleri_listele çıktısından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-14")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-14";

        var result = await availability.GetAvailableVeterinariansAsync(hizmetId, date);
        if (!result.Success) return result.Message ?? "İşlem başarısız.";
        if (result.Data!.Count == 0) return "Bu hizmet ve tarih için uygun saat bulunamadı.";

        return JsonSerializer.Serialize(result.Data, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan aşılarını (kaç gün kaldığıyla) döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var (pet, error) = await FindPetAsync(hayvanAdi);
        if (pet == null) return error!;

        var result = await vaccinations.GetScheduleAsync(pet.Id, UserId);
        return result.Success
            ? JsonSerializer.Serialize(result.Data, JsonOptions)
            : result.Message ?? "İşlem başarısız.";
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Çakışma veya müsaitlik sorunu varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Hekim Id'si (uygun_saatler çıktısındaki veterinarianId)")] int hekimId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-14 10:00")] string baslangic)
    {
        if (!DateTime.TryParseExact(baslangic, ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return "Başlangıç zamanı yyyy-MM-dd HH:mm biçiminde olmalıdır. Örnek: 2026-12-14 10:00";

        var (pet, error) = await FindPetAsync(hayvanAdi);
        if (pet == null) return error!;

        var result = await appointments.CreateAsync(UserId, new AppointmentInputDto
        {
            PetId = pet.Id,
            ServiceId = hizmetId,
            VeterinarianId = hekimId,
            StartTime = start
        });

        return result.Success
            ? "Randevu oluşturuldu, onay bekleniyor.\n" + JsonSerializer.Serialize(result.Data, JsonOptions)
            : "Randevu oluşturulamadı: " + (result.Message ?? "bilinmeyen hata");
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının tüm randevularını durumlarıyla birlikte listeler.")]
    public async Task<string> Randevularim() =>
        JsonSerializer.Serialize(await appointments.GetMyAppointmentsAsync(UserId), JsonOptions);

    // Yalnızca giriş yapan kullanıcının hayvanları arasında arar
    private async Task<(PetDto? Pet, string? Error)> FindPetAsync(string name)
    {
        var mine = await pets.GetMyPetsAsync(UserId);
        var matches = mine
            .Where(p => string.Compare(p.Name, name.Trim(), Tr, CompareOptions.IgnoreCase) == 0)
            .ToList();

        return matches.Count switch
        {
            1 => (matches[0], null),
            0 => (null, $"'{name}' adında bir evcil hayvanınız bulunamadı."),
            _ => (null, $"'{name}' adında birden fazla hayvanınız var. Lütfen ayırt edici bir ad kullanın.")
        };
    }
}