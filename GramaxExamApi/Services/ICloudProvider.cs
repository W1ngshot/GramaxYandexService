namespace GramaxExamApi.Services;

public interface ICloudProvider
{
    public Task<string?> GetPortalIpAsync(string projectCipher);

    public Task<string> CreatePortalAsync(string projectCipher);

    public Task DeletePortalAsync(string projectCipher);
}