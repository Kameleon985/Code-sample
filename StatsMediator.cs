using Godot;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public partial class StatsMediator : Node    
{
    readonly List<StatModifier> listModifiers = new();
    readonly Dictionary<StatCache, IEnumerable<StatModifier>> modifiersCache = new();
    readonly IStatModifierApplicationOrder order = new NormalStatModifierOrder();

    public void PerformQuery(object sender, Query query)
    {
        var statCache = new StatCache(query.StatType, query.StatProperty);
        if (!modifiersCache.ContainsKey(statCache))
        {
            modifiersCache[statCache] = listModifiers.Where(modifier => modifier.Type == query.StatType && modifier.StatProperty == query.StatProperty).ToList();
        }
        query.Value = order.Apply(modifiersCache[statCache], query.Value);
    }

    void InvalidateCache(StatCache statCache)
    {
        modifiersCache.Remove(statCache);
    }

    public void AddModifier(StatModifier modifier)
    {
        listModifiers.Add(modifier);
        InvalidateCache(new StatCache(modifier.Type, modifier.StatProperty));
        modifier.MarkedForRemoval = false;

        modifier.OnDispose += _ => InvalidateCache(new StatCache(modifier.Type, modifier.StatProperty));
        modifier.OnDispose += _ => listModifiers.Remove(modifier);
    }

    public override void _EnterTree()
    {
        base._EnterTree();
        SignalBus.DateUpdate += (string timePeriod) =>
        {
            foreach (var modifier in listModifiers.Where(modifier => modifier.MarkedForRemoval).ToList())
            {
                modifier.Dispose();
            }
        };
    }

    public float GetStatValue(StatType statType, StatProperty statProperty)
    {
        var stat = GlobalRefs.Instance.GetStat(statType);
        if (stat == null)
        {
            GD.PrintErr($"Stat of type {statType} not found!");
            return -1;
        }
        
        float StatPropertyValue = -1;
        switch (statProperty)
        {
            case StatProperty.Value:
                StatPropertyValue =  stat.Value;
                break;
            case StatProperty.AssignedProduction:
                StatPropertyValue = stat.AssignedProduction;
                break;
            case StatProperty.ProductionEfficiency:
                StatPropertyValue = stat.ProductionEfficiency;
                break;
            default:
                GD.PrintErr($"StatProperty of type {statProperty} not recognized for {statType}");
                return -1;
        }
        var q = new Query(statType, StatPropertyValue, statProperty);
        PerformQuery(this, q);
        return q.Value;
    }

    
}

public class Query
{
    public readonly StatType StatType;
    public readonly StatProperty StatProperty;
    public float Value;

    public Query(StatType statType, float value, StatProperty statProperty)
    {
        StatType = statType;
        Value = value;
        StatProperty = statProperty;
    }
}
public struct StatCache
{
    public StatType Type { get; }
    public StatProperty Property { get; }
    public StatCache(StatType type, StatProperty property)
    {
        Type = type;
        Property = property;
    }
}