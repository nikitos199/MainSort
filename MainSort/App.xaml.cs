using System.Windows;
using LibVLCSharp.Shared;
using MainSort.Data;

namespace MainSort
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Инициализация ядра LibVLC для воспроизведения видео при наведении
            Core.Initialize();

            // Автоматическое создание базы данных SQLite при первом запуске
            using var db = new AppDbContext();
            db.Database.EnsureCreated();
        }
    }
}