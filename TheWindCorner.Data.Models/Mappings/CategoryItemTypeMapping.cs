namespace TheWindCorner.Data.Models.Mappings
{
    using TheWindCorner.Data.Models.Enums;

    public static class CategoryItemTypeMapping
    {
        private static readonly IReadOnlyDictionary<Category,
            IReadOnlyCollection<ItemType>> Mapping =
            new Dictionary<Category, IReadOnlyCollection<ItemType>>
            {
                [Category.Windsurf] = Array.AsReadOnly(new[]
                {
                    ItemType.Board,
                    ItemType.Sail,
                    ItemType.Mast,
                    ItemType.Boom,
                    ItemType.Extension,
                    ItemType.Fin,
                    ItemType.Baseplate,
                    ItemType.Harness,
                    ItemType.Foil,
                    ItemType.Gearbag,
                    ItemType.Other
                }),

                [Category.Kitesurf] = Array.AsReadOnly(new[]
                {
                    ItemType.Board,
                    ItemType.Kite,
                    ItemType.Bar,
                    ItemType.Harness,
                    ItemType.Foil,
                    ItemType.Gearbag,
                    ItemType.Other
                }),

                [Category.Wingfoil] = Array.AsReadOnly(new[]
                {
                    ItemType.Board,
                    ItemType.Wing,
                    ItemType.Foil,
                    ItemType.Harness,
                    ItemType.Gearbag,
                    ItemType.Other
                }),

                [Category.Other] = Array.AsReadOnly(new[]
                {
                    ItemType.Other
                })
            };

        public static IReadOnlyCollection<ItemType> GetItemTypes(
            Category category)
        {
            return Mapping.TryGetValue(category, out var itemTypes)
                ? itemTypes
                : Array.Empty<ItemType>();
        }

        public static bool IsValidCombination(
            Category category, ItemType itemType)
        {
            return GetItemTypes(category).Contains(itemType);
        }
    }
}