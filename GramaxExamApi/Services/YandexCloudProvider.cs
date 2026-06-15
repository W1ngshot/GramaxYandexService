using System.Diagnostics;
using System.Text.Json;

namespace GramaxExamApi.Services;

public class YandexCloudProvider : ICloudProvider
{
    private async Task<string> RunBashCommandAsync(string command)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "bash",
                Arguments = $"-c \"{command.Replace("\"", "\\\"")}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new Exception($"Команда завершилась с ошибкой: {error}");

        return output;
    }

    public async Task<string?> GetPortalIpAsync(string projectCipher)
    {
        try
        {
            var command = $"yc compute instance get --name {projectCipher}-docker-engine --format json";
            var output = await RunBashCommandAsync(command);

            using var doc = JsonDocument.Parse(output);
            var root = doc.RootElement;

            var ip = root.GetProperty("network_interfaces")[0]
                .GetProperty("primary_v4_address")
                .GetProperty("one_to_one_nat")
                .GetProperty("address")
                .GetString();
            return ip;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string> CreatePortalAsync(string projectCipher)
    {
        var existingIp = await GetPortalIpAsync(projectCipher);

        if (existingIp != null)
            return existingIp;

        var registryId = "crp2deptmkrs7lpdkj4c";

        var composeContent = $@"
            services:
              gramax:
                image: cr.yandex/{registryId}/docportal:v1
                container_name: {projectCipher}-portal
                restart: unless-stopped
                ports:
                  - 80:80
                environment:
                  - PORT=80
                  - ADMIN_LOGIN=admin
                  - ADMIN_PASSWORD=password
                volumes:
                  - catalogs:/app/data

            volumes:
              catalogs:
                name: ""{projectCipher}-catalogs""
            ";

        var composeFilePath = Path.GetTempFileName();
        await File.WriteAllTextAsync(composeFilePath, composeContent);

        try
        {
            var command =
                $@"yc compute instance create \
                --name {projectCipher}-docker-engine \
                --zone ru-central1-d \
                --network-interface subnet-name=pr16-subnet,nat-ip-version=ipv4 \
                --create-boot-disk name={projectCipher}-bootdisk,type=network-ssd,size=25,image-family=container-optimized-image,image-folder-id=standard-images \
                --memory 4 \
                --cores 2 \
                --core-fraction 20 \
                --platform standard-v3 \
                --preemptible \
                --hostname {projectCipher}-portal \
                --service-account-name sa \
                --metadata-from-file docker-compose=""{composeFilePath}"" \
                --metadata ssh-keys=""{projectCipher}-user:$(cat ~/.ssh/id_ed25519.pub)""";

            await RunBashCommandAsync(command);
        }
        finally
        {
            if (File.Exists(composeFilePath))
            {
                File.Delete(composeFilePath);
            }
        }

        var newIp = await GetPortalIpAsync(projectCipher);
        return newIp ?? throw new Exception("Can't get ip for created VM.");
    }

    public async Task DeletePortalAsync(string projectCipher)
    {
        var command = $"yc compute instance delete --name {projectCipher}-docker-engine";
        await RunBashCommandAsync(command);
    }
}