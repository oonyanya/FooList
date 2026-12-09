using FooProject.Collection.DataStore;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace FooProject.Collection
{
    // Source - https://stackoverflow.com/a/75291475
    // Posted by Prince Owen, modified by community. See post 'Timeline' for change history
    // Retrieved 2026-11-23, License - CC BY-SA 4.0

    internal class ChunkedSequence<T>
    {
        private IBigListSequenceSegment<T> _first;
        private IBigListSequenceSegment<T> _current;

        private bool _changed;
        private ReadOnlySequence<T>? _sequence;

        public ChunkedSequence()
        {
            _first = _current = null;
            _sequence = null;
            _changed = false;
        }

        public void Append(IPinableContainerStore<IComposableList<T>> store, IPinableContainer<IComposableList<T>> pinable, int start,int count)
        {
            if(pinable.IsAvailableImmdiately)
            {
                using (var pin = store.Get(pinable))
                {
                    var seq = pin.Content.Slice(start, count);
                    this.Append(seq);
                }
            }
            else
            {
                if (_current == null)
                {
                    _first = _current = new BigListSequenceSegment<T>(store,pinable,start,count);
                }
                else
                {
                    _current = _current.Append(store, pinable, start, count);
                }
                _changed = true;
            }
        }

        public void Append(ReadOnlySequence<T> sequence)
        {
            SequencePosition pos = sequence.Start;
            while (sequence.TryGet(ref pos, out ReadOnlyMemory<T> mem, true))
            {
                Append(mem);
            }
        }

        public void Append(ReadOnlyMemory<T> memory)
        {
            if (_current == null)
            {
                _first = _current = new ReadOnlyChunk<T>(memory);
            }
            else
            {
                _current = _current.Append(memory);
            }

            _changed = true;
        }

        internal ReadOnlySequence<T> GetSequence()
        {
            if (_changed)
            {
                _sequence = new ReadOnlySequence<T>((ReadOnlySequenceSegment<T>)_first, 0, (ReadOnlySequenceSegment<T>)_current, ((ReadOnlySequenceSegment<T>)_current).Memory.Length);
            }
            else if (_sequence == null)
            {
                _sequence = new ReadOnlySequence<T>();
            }

            return _sequence.Value;
        }

    }
}
