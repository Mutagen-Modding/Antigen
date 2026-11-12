using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;

namespace Antigen.Skyrim.Extensions;

public static class ConditionExtensions
{
    /// <summary>
    /// Split a condition list into OR blocks, where at least one condition from each block must pass
    /// </summary>
    /// <param name="conditions"></param>
    /// <returns></returns>
    public static IEnumerable<IEnumerable<IConditionGetter>> SplitOrBlocks(this IEnumerable<IConditionGetter> conditions)
    {
        List<IConditionGetter> block = [];
        foreach (var condition in conditions)
        {
            block.Add(condition);
            if (!condition.Flags.HasFlag(Condition.Flag.OR))
            {
                yield return block;
                block = [];
            }
        }
        if (block.Count > 0)
            yield return block;
    }

    public static float? GetInitialValue(this IConditionGlobalGetter condition, ILinkCache linkCache)
    {
        if (condition.ComparisonValue.TryResolve(linkCache, out var global))
        {
            return global switch
            {
                IGlobalFloatGetter globalFloatGetter => globalFloatGetter.Data,
                IGlobalIntGetter globalIntGetter => globalIntGetter.Data,
                IGlobalShortGetter globalShortGetter => globalShortGetter.Data,
                _ => throw new InvalidOperationException($"Unexpected global type {global.GetType().Name}")
            };
        }

        return null;
    }

    public static bool IsTrue(this IConditionGetter condition, ILinkCache linkCache)
    {
        return condition switch
        {
            IConditionGlobalGetter conditionGlobal => conditionGlobal.CompareOperator switch
            {
                CompareOperator.EqualTo => conditionGlobal.GetInitialValue(linkCache) == 1,
                CompareOperator.NotEqualTo => conditionGlobal.GetInitialValue(linkCache) != 1,
                CompareOperator.GreaterThan => conditionGlobal.GetInitialValue(linkCache) > 1,
                CompareOperator.GreaterThanOrEqualTo => conditionGlobal.GetInitialValue(linkCache) >= 1,
                CompareOperator.LessThan => conditionGlobal.GetInitialValue(linkCache) < 1,
                CompareOperator.LessThanOrEqualTo => conditionGlobal.GetInitialValue(linkCache) <= 1,
                _ => throw new InvalidOperationException($"Unexpected comparison operator {conditionGlobal.CompareOperator}")
            },
            IConditionFloatGetter conditionFloat => conditionFloat.IsTrue(),
            _ => throw new InvalidOperationException($"Unexpected condition type {condition.GetType().Name}")
        };
    }

    public static bool IsTrue(this IConditionFloatGetter conditionFloat)
    {
        return conditionFloat.CompareOperator switch
        {
            CompareOperator.EqualTo => conditionFloat.ComparisonValue == 1,
            CompareOperator.NotEqualTo => conditionFloat.ComparisonValue != 1,
            CompareOperator.GreaterThan => conditionFloat.ComparisonValue > 1,
            CompareOperator.GreaterThanOrEqualTo => conditionFloat.ComparisonValue >= 1,
            CompareOperator.LessThan => conditionFloat.ComparisonValue < 1,
            CompareOperator.LessThanOrEqualTo => conditionFloat.ComparisonValue <= 1,
            _ => throw new InvalidOperationException($"Unexpected comparison operator {conditionFloat.CompareOperator}")
        };
    }

    public static bool IsFalse(this IConditionGetter condition, ILinkCache linkCache)
    {
        return !condition.IsTrue(linkCache);
    }

    public static bool IsFalse(this IConditionFloatGetter conditionFloat)
    {
        return !conditionFloat.IsTrue();
    }
}
