using Antigen.SDK.Caches;
using Mutagen.Bethesda.Plugins.Assets;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim.Records.Assets.VoiceType;

namespace Antigen.Skyrim.Caches;

public class VoiceTypeAssetLookupProvider(UsageCacheProvider usageCacheProvider) : ICacheConstructor
{
    public Type CacheType => typeof(VoiceTypeAssetLookup);

    public object Construct(
        ILinkCache linkCache,
        IProvideCaches provideCaches)
    {
        var immutableAssetLinkCache = linkCache.CreateImmutableAssetLinkCache();

        var ret = new VoiceTypeAssetLookup();
        if (usageCacheProvider.Construct(linkCache, provideCaches) is  not ILinkUsageCache linkUsageCache) throw new InvalidOperationException("Could not construct usage cache");

        ret.Prep(immutableAssetLinkCache, linkUsageCache);
        return ret;
    }
}
