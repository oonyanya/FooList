using FooProject.Collection.DataStore;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace FooProject.Collection
{
    internal interface IBigListSequenceSegment<T>
    {
        IBigListSequenceSegment<T> Append(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable, int start, int length);
        IBigListSequenceSegment<T> Append(ReadOnlyMemory<T> memory);
    }

    internal sealed class ReadOnlyChunk<_T> : ReadOnlySequenceSegment<_T>, IBigListSequenceSegment<_T>
    {
        public ReadOnlyChunk(ReadOnlyMemory<_T> memory)
        {
            Memory = memory;
        }

        public ReadOnlyChunk(ReadOnlyMemory<_T> memory,long runningIndex)
        {
            Memory = memory;
            RunningIndex = runningIndex;
        }

        public IBigListSequenceSegment<_T> Append(ReadOnlyMemory<_T> memory)
        {
            ReadOnlyChunk<_T> nextChunk = new ReadOnlyChunk<_T>(memory, RunningIndex + Memory.Length);

            Next = nextChunk;
            return nextChunk;
        }

        public IBigListSequenceSegment<_T> Append(IPinableContainerStore<IComposableList<_T>> store, IPinableContainer<IComposableList<_T>> pinable, int start, int length)
        {
            if (length == 0)
                return null;

            BigListSequenceSegment<_T> nextChunk = new BigListSequenceSegment<_T>(store, pinable, start, length, RunningIndex + length);

            Next = nextChunk;
            return nextChunk;
        }
    }

    internal sealed class BigListSequenceSegment<T> : ReadOnlySequenceSegment<T>, IBigListSequenceSegment<T>, IDisposable
    {
        MemoryManager<T> manager;
        public BigListSequenceSegment(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable, int start, int length)
        {
            this.manager = new BigListMemoryManager<T>(store, pinable, start, length);
            this.Memory = this.manager.Memory;
            RunningIndex = 0;
        }

        public BigListSequenceSegment(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable, int start, int length, long runningIndex)
        {
            this.manager = new BigListMemoryManager<T>(store, pinable, start, length);
            this.Memory = this.manager.Memory;
            RunningIndex = runningIndex;
        }

        public IBigListSequenceSegment<T> Append(ReadOnlyMemory<T> memory)
        {
            var nextChunk = new ReadOnlyChunk<T>(memory, RunningIndex + Memory.Length);

            Next = nextChunk;
            return nextChunk;
        }

        public IBigListSequenceSegment<T> Append(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable, int start, int length)
        {
            if (length == 0)
                return null;

            var nextChunk = new BigListSequenceSegment<T>(store, pinable, start, length, RunningIndex + length);

            Next = nextChunk;
            return nextChunk;
        }
        private void Dispose(bool disposing)
        {
            if (disposing)
            {
                ((IDisposable)manager).Dispose();
            }
        }

        void IDisposable.Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        ~BigListSequenceSegment() => Dispose(false);
    }

    internal class BigListMemoryManager<T> : MemoryManager<T>
    {
        IPinableContainerStore<IComposableList<T>> currentStore;
        IPinableContainer<IComposableList<T>> current;
        int container_start,container_legth;


        public BigListMemoryManager(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable,int start,int length)
        {
            this.currentStore = store;
            this.current = pinable;
            this.container_start = start;
            this.container_legth = length;
        }

        public override Memory<T> Memory =>CreateMemory(this.container_start, this.container_legth);

        ReadOnlySequence<T> GetSequence()
        {
            IComposableList<T> pinned_content;
            using (var pined = this.currentStore.Get(this.current))
            {
                pinned_content = pined.Content;
            }
            pinned_content.Compaction();
            var seq = pinned_content.Slice(this.container_start, this.container_legth);
            return seq;
        }

        public override Span<T> GetSpan()
        {
            if (this.currentStore == null)
                throw new ObjectDisposedException("");

            var seq = this.GetSequence();
            if (seq.IsSingleSegment)
            {
                var current_memory = seq.First;
#if NET6_0_OR_GREATER
                return MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(current_memory.Span), container_legth);
#else
                unsafe
                {
                    var span = new Span<T>(Unsafe.AsPointer(ref MemoryMarshal.GetReference(current_memory.Span)), container_legth);
                    return span;
                }
#endif
            }
            throw new InvalidOperationException("ReadonlySeqence must be single segment in PinableConteinr");
        }

        public override MemoryHandle Pin(int elementIndex = 0)
        {
            if (this.currentStore == null)
                throw new ObjectDisposedException("");

            var seq = this.GetSequence();
            if (seq.IsSingleSegment)
            {
                var current_memory = seq.First.Slice(elementIndex);
                return current_memory.Pin();
            }
            throw new InvalidOperationException("ReadonlySeqence must be single segment in PinableConteinr");
        }

        public override void Unpin()
        {
        }

        protected override void Dispose(bool disposing)
        {
            this.current = null;
            this.currentStore = null;
        }
    }
}
