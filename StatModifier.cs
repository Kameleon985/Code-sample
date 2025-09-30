using Godot;
using System;

[GlobalClass]
public partial class StatModifier : Resource
{
    [Export]
    public StatType Type { get; set; }
    [Export]
    public float Value { get; set; }
    [Export]
    public Variant.Operator OperatorType { get; set; } = Variant.Operator.Add;
    [Export]
    public float Duration { get; set; }
    [Export]
    public StatProperty StatProperty { get; set; } = StatProperty.Value;

    public IOperationStrategy Strategy { get; set; }

    public bool MarkedForRemoval { get; set; }

    public event Action<StatModifier> OnDispose = delegate { };

    public StatModifier()
    {

    }

    public StatModifier(StatType type, IOperationStrategy strategy, float duration, StatProperty statProperty)
    {
        Type = type;
        Strategy = strategy;
        StatProperty = statProperty;
        if (duration <= 0) return;

        SignalBus.NewDayEvent += (int day) =>
        {
            duration -= 1;
            if (duration <= 0)
            {
                MarkedForRemoval = true;
            }
        };
    }

    public void Handle(object sender, Query query)
    {
        if (query.StatType == Type)
        {
            query.Value = Strategy.Calculate(query.Value);
        }
    }

    protected override void Dispose(bool disposing)
    {
        OnDispose?.Invoke(this);
        base.Dispose(disposing);
    }
}