// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Caching
{
    /// <summary>
    /// A least-recently-used eviction policy backed by a linked list and a dictionary, so every operation is O(1).
    /// The most recently used key stays at the front of the list and the least recently used key stays at the back.
    /// </summary>
    /// <typeparam name="TKey">The cache key type. Must not be null.</typeparam>
    public sealed class LruEvictionPolicy<TKey> : IEvictionPolicy<TKey> where TKey : notnull
    {
        private readonly Dictionary<TKey, LinkedListNode<TKey>> _nodes = new Dictionary<TKey, LinkedListNode<TKey>>();
        private readonly LinkedList<TKey> _order = new LinkedList<TKey>();

        /// <summary>
        /// Clears all tracking state held by the policy.
        /// </summary>
        public void Clear()
        {
            _nodes.Clear();
            _order.Clear();
        }

        /// <summary>
        /// Tracks that a key was accessed, moving it to the most recently used position.
        /// </summary>
        /// <param name="key">The key that was accessed.</param>
        public void OnAccessed(TKey key)
        {
            LinkedListNode<TKey> node = _nodes[key];
            _order.Remove(node);
            _order.AddFirst(node);
        }

        /// <summary>
        /// Tracks that a key was added, marking it as the most recently used key.
        /// </summary>
        /// <param name="key">The key that was added.</param>
        public void OnAdded(TKey key)
        {
            LinkedListNode<TKey> node = new LinkedListNode<TKey>(key);
            _order.AddFirst(node);
            _nodes[key] = node;
        }

        /// <summary>
        /// Tracks that a key was removed, dropping it from the tracking structures.
        /// </summary>
        /// <param name="key">The key that was removed.</param>
        public void OnRemoved(TKey key)
        {
            if (_nodes.TryGetValue(key, out LinkedListNode<TKey>? node))
            {
                _nodes.Remove(key);
                _order.Remove(node);
            }
        }

        /// <summary>
        /// Selects the least recently used key as the victim.
        /// </summary>
        /// <returns>The least recently used key.</returns>
        /// <exception cref="InvalidOperationException">The policy is empty and has no victim to select.</exception>
        public TKey SelectVictim()
        {
            LinkedListNode<TKey>? last = _order.Last;
            if (last == null)
            {
                throw new InvalidOperationException("The eviction policy is empty and has no victim to select.");
            }

            return last.Value;
        }
    }
}
