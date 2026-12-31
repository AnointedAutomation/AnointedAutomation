// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class TempJsonCapture
    {
        [Fact]
        public void Capture()
        {
            MoralConcept[] roots =
            {
                new Pride(), new Deceit(), new Hatred(), new Rebellion(), new Idolatry(),
                new Lust(), new Greed(), new Sloth(), new Envy(), new Ingratitude(), new Gluttony(),
            };

            using (StreamWriter writer = new StreamWriter("/tmp/opencode/root-json.txt", false))
            {
                foreach (MoralConcept root in roots)
                {
                    writer.WriteLine(root.GetType().Name + "=" + JsonSerializer.Serialize(root, root.GetType()));
                }
            }

            Assert.Equal(11, roots.Length);
        }
    }
}
