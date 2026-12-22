using OptimizerS.Windows;

public class ServiceReaderTests
{
    [IsolatedFact]
    public void ReadConfigAndDependenciesWithoutControlRights()
    {
        var reader = new ServiceReader();
        var service = Assert.Single(reader.Read(), row => row.Name == "RpcSs");
        Assert.Equal("Çalışıyor", service.State);
        var info = reader.ReadDetails(service.Name);
        Assert.Null(info.Error);
        Assert.NotEqual("Kayıt yok", info.Dependents);
        Assert.NotNull(reader.ReadDetails("OptimizerS-Missing-" + Guid.NewGuid()).Error);
    }
}
