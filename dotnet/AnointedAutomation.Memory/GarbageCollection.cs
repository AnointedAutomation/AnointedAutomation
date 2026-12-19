// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
// Edited 2026-10-28: a refused no-GC region is logged instead of swallowed.
﻿using System;
using System.Diagnostics.CodeAnalysis;
using AnointedAutomation.Optimization.Logging;

// Stewarded by Alexander Fields

namespace AnointedAutomation.Optimization.Memory
{
    /// <summary>
    /// Provides functionality for managing garbage collection and memory optimization.
    /// </summary>
    public class GarbageCollection
    {
        private readonly object _gate = new object();

        /// <summary>
        /// Initializes a new instance of the <see cref="GarbageCollection"/> class.
        /// </summary>
        public GarbageCollection()
        {
        }

        /// <summary>
        /// Performs garbage collection and attempts to optimize memory usage.
        /// </summary>
        /// <param name="state">An optional state object (unused).</param>
        [SuppressMessage("Major Code Smell", "S1215:GC.Collect should not be called", Justification = "Forcing a collection is the purpose of this helper.")]
        public void PerformGarbageCollection(object? state)
        {
            lock (_gate)
            {
                // Perform garbage collection
                GC.Collect();
                GC.WaitForPendingFinalizers();

                // Attempt to return memory to the OS
                ReturnUnusedMemoryToOS();
                //Log the finish?
            }
        }

        /// <summary>
        /// Attempts to return unused memory to the operating system by utilizing no GC regions.
        /// </summary>
        private static void ReturnUnusedMemoryToOS()
        {
            // Attempt to return unused memory to the OS
            // This can fail if memory is still in use
            long memorySize = GC.GetTotalMemory(false);

            // Check if it's feasible to enter a no GC region
            if (memorySize > 0)
            {
                try
                {
                    // Attempt to allocate a no GC region, if successful return memory
                    if (GC.TryStartNoGCRegion(memorySize))
                    {
                        // End the no GC region and force the GC to return memory
                        GC.EndNoGCRegion();
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentOutOfRangeException)
                {
                    // ArgumentOutOfRangeException: the heap is larger than the runtime allows for a no-GC region.
                    LogMessage.Warning($"GarbageCollection.ReturnUnusedMemoryToOS: no-GC region of {memorySize} bytes refused", ex);
                }
            }
        }
    }
}
