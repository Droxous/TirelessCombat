using Dalamud.Plugin;
using ECommons.DalamudServices;
using ECommons.EzIpcManager;
using ECommons.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace TirelessCombat.Control;

/// <summary>
///     Offers the methods marked with <see cref="EzIPCAttribute" /> to other plugins under a name of choice, and can take them off again
///     or leave them alone. That is why the usual helper isn't used: it always takes them off, also when they belong to somebody else by then.
/// </summary>
internal sealed class CallNames(string prefix, object? provider, Type type)
{
    private readonly List<Action> off = [];

    public bool IsOn => this.off.Count > 0;

    public void Register()
    {
        if (this.IsOn)
            return;
        var flags = BindingFlags.Public | BindingFlags.NonPublic | (provider is null ? BindingFlags.Static : BindingFlags.Instance);
        foreach (var method in type.GetMethods(flags))
        {
            if (method.GetCustomAttribute<EzIPCAttribute>() is not { } call)
                continue;
            var name = $"{prefix}.{call.IPCName ?? method.Name}";
            try
            {
                this.off.Add(Register(name, method));
            }
            catch (Exception e)
            {
                PluginLog.Error($"Can't offer {name}: {e}");
            }
        }
    }

    /// <summary>Takes them off.</summary>
    public void Unregister()
    {
        foreach (var remove in this.off)
        {
            try
            {
                remove();
            }
            catch (Exception e)
            {
                PluginLog.Warning($"Can't take off a call of {prefix}: {e.Message}");
            }
        }

        this.off.Clear();
    }

    /// <summary>Somebody else answers them now.</summary>
    public void Forget() => this.off.Clear();

    private Action Register(string name, MethodInfo method)
    {
        var parameters = method.GetParameters().Select(x => x.ParameterType).ToArray();
        var isAction = method.ReturnType == typeof(void);
        Type[] types = [.. parameters, isAction ? typeof(object) : method.ReturnType];
        var create = typeof(IDalamudPluginInterface).GetMethods()
            .First(x => x.Name == nameof(IDalamudPluginInterface.GetIpcProvider) && x.GetGenericArguments().Length == types.Length && x.GetParameters().Length == 1);
        var gate = create.MakeGenericMethod(types).Invoke(Svc.PluginInterface, [name])!;
        var shape = Expression.GetDelegateType([.. parameters, method.ReturnType]);
        var answer = method.IsStatic ? method.CreateDelegate(shape) : method.CreateDelegate(shape, provider);
        gate.GetType().GetMethod(isAction ? "RegisterAction" : "RegisterFunc")!.Invoke(gate, [answer]);
        return () => gate.GetType().GetMethod(isAction ? "UnregisterAction" : "UnregisterFunc")!.Invoke(gate, null);
    }
}
