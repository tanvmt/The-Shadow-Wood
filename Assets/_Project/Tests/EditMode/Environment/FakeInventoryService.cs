using System.Collections.Generic;
using TheShadowWood.Core.Items;

namespace TheShadowWood.Environment.Tests
{
    public sealed class FakeInventoryService : IInventoryService
    {
        private readonly List<ItemStack> _items = new List<ItemStack>();

        public IReadOnlyList<ItemStack> Items => _items;

        public int Count(ItemDefinition item)
        {
            int count = 0;
            foreach (ItemStack stack in _items)
            {
                if (stack.Item == item)
                {
                    count += stack.Count;
                }
            }

            return count;
        }

        public bool Has(ItemDefinition item, int count = 1)
        {
            return item != null && Count(item) >= count;
        }

        public bool TryAdd(ItemDefinition item, int count = 1)
        {
            _items.Add(new ItemStack(item, count));
            return true;
        }

        public bool TryRemove(ItemDefinition item, int count = 1)
        {
            return _items.RemoveAll(stack => stack.Item == item) > 0;
        }
    }
}
