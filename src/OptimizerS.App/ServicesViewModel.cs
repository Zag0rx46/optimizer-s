using OptimizerS.Core;

namespace OptimizerS.App;

public sealed record ServiceItem(string Name, string Title, string State, int Pid, int Members,
    long? Bytes, string? Publisher)
{
    public string Host => Members == 0 ? "—" : Members == 1 ? Pid.ToString() : $"{Pid}  ·  {Members} hizmet";
    public string Memory => Members > 1 && Bytes == null ? "Ortak" : Format.Size(Bytes);
}

public sealed class ServicesViewModel : Bindable
{
    private readonly Dictionary<string, ServiceDetails> details = new();
    private IReadOnlyList<ServiceGroup> all = [];
    public List<ServiceItem> Rows { get; private set; } = [];
    public string Summary { get; private set; } = "Henüz incelenmedi";
    public bool ThirdParty { get; private set; }
    public string DetailTitle { get; private set; } = "Hizmet ayrıntıları";
    public string Detail { get; private set; } = "Ayrıntıları görmek için bir hizmet seçin.";

    public bool Loaded { get; private set; }
    public void Reset()
    {
        Apply([]);
        Loaded = false;
        Summary = "Henüz sonuç yok";
        Changed("");
    }
    public void Apply(IReadOnlyList<ServiceGroup> groups)
    {
        Loaded = true;
        all = groups;
        details.Clear();
        ThirdParty = false;
        DetailTitle = "Hizmet ayrıntıları";
        Detail = "Ayrıntıları görmek için bir hizmet seçin.";
        Refresh();
    }
    public IEnumerable<string> Unchecked() => all.Select(g => g.Row.Name).Where(n => !details.ContainsKey(n));
    public ServiceDetails? Lookup(string name) => details.GetValueOrDefault(name);
    public void Cache(string name, ServiceDetails value) => details[name] = value;
    public void Filter(bool enabled) { ThirdParty = enabled; Refresh(); }
    private void Refresh()
    {
        Rows = all.Where(g => !ThirdParty || Lookup(g.Row.Name)?.ThirdParty == true)
            .Select(g => new ServiceItem(g.Row.Name, g.Row.Title, g.Row.State, g.Row.Pid,
                g.Members, g.Bytes, Lookup(g.Row.Name)?.Publisher))
            .OrderByDescending(x => x.Pid > 0).ThenBy(x => x.Title).ToList();
        Summary = $"{Rows.Count:N0} hizmet  ·  {Rows.Count(x => x.State == "Çalışıyor")} çalışıyor";
        if (ThirdParty) Summary += $"  ·  {all.Count(x => Lookup(x.Row.Name)?.Publisher == null)} doğrulanamadı";
        Changed("");
    }
    public void Describe(string text)
    {
        DetailTitle = "Hizmet ayrıntıları";
        Detail = text;
        Changed(nameof(DetailTitle));
        Changed(nameof(Detail));
    }
    public void Describe(string name, ServiceDetails info)
    {
        Cache(name, info);
        DetailTitle = $"{name}   ·   {info.Start}   ·   {info.Publisher ?? "Yayıncı bilinmiyor"}";
        Detail = $"{info.Description}\nGereken hizmetler   {info.Requires}\nBağlı hizmetler   {info.Dependents}";
        Changed(nameof(DetailTitle));
        Changed(nameof(Detail));
    }
}
