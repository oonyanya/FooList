using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;

namespace FooProject.Collection.DataStore
{
    public sealed class MemoryPinableContentDataStore<T> : PinableContentDataStoreBase<T>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool TryGet(IPinableContainer<T> pinableContainer, out IPinnedContent<T> result)
        {
            result = new PinnedContent<T>(pinableContainer,this);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void Set(IPinableContainer<T> pinableContainer)
        {
            return;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override IPinableContainer<T> CreatePinableContainer(T content)
        {
            return new PinableContainer<T>(content) { ID = nameof(MemoryPinableContentDataStore<T>) };
        }
    }
}
