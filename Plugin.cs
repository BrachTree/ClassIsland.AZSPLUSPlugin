using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using ClassIsland.AZSPlusPlugin.Views;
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
    }
}
