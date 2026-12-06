using System.IO;
using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using ClassIsland.AZSPlusPlugin.Services;
using ClassIsland.AZSPlusPlugin.Services.NotificationProviders;
using ClassIsland.AZSPlusPlugin.Views;
using ClassIsland.AZSPlusPlugin.Views.SettingsPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClassIsland.AZSPlusPlugin;

[PluginEntrance]
public class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        // 注册文本轮播组件
        services.AddComponent<TextCyclerComponent, TextCyclerSettingsControl>();

        // 注册生日显示组件
        services.AddComponent<BirthdayComponent, BirthdaySettingsControl>();

        // 注册插件设置服务（设置保存在插件配置目录下的 azsplus-settings.json）
        services.AddSingleton(new AzsPlusSettingsService(Path.Combine(PluginConfigFolder, "azsplus-settings.json")));
        services.AddSingleton<BirthdayReminderService>();

        // 在设置窗口侧边栏注册 AZS.Plus 页面
        services.AddSettingsPage<AzsPlusSettingsPage>();

        // 注册生日强提醒提供方
        services.AddNotificationProvider<BirthdayReminderNotificationProvider>();

        // 注册遮罩接管服务（隐藏 ClassIsland 自带提醒遮罩的底色）
        services.AddSingleton<MaskOverrideService>();
        services.AddHostedService(provider => provider.GetRequiredService<MaskOverrideService>());
    }
}
