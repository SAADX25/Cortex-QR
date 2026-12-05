using CortexQR.Models;

namespace CortexQR.Services.Interfaces;

public interface IUserConfigService
{
    UserSettings Load();
    void Save(UserSettings settings);
}
