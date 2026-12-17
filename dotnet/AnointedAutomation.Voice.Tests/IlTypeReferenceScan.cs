// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>
    /// Finds the forbidden type and member references made by the IL of one type. Reading the method bodies attributes a
    /// reference to the type that actually makes it, which an assembly-wide metadata scan cannot do.
    /// </summary>
    internal static class IlTypeReferenceScan
    {

        internal static List<string> Find(Type type, string[] forbiddenNames)
        {
            List<string> found = new List<string>();
            using (FileStream stream = File.OpenRead(type.Assembly.Location))
            using (PEReader pe = new PEReader(stream))
            {
                MetadataReader reader = pe.GetMetadataReader();
                Dictionary<int, string> forbiddenTokens = ForbiddenTokens(reader, forbiddenNames);
                if (forbiddenTokens.Count == 0)
                {
                    return found;
                }

                foreach (MethodDefinitionHandle handle in FindDefinition(reader, type).GetMethods())
                {
                    MethodDefinition method = reader.GetMethodDefinition(handle);
                    if (method.RelativeVirtualAddress == 0)
                    {
                        continue;
                    }

                    ImmutableArray<byte> il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILContent();
                    for (int i = 0; i + 4 <= il.Length; i++)
                    {
                        int token = il[i] | (il[i + 1] << 8) | (il[i + 2] << 16) | (il[i + 3] << 24);
                        if (forbiddenTokens.TryGetValue(token, out string? name) && name != null)
                        {
                            found.Add(type.Name + " calls " + name);
                            break;
                        }
                    }
                }
            }

            return found;
        }
        internal static bool IsScannable(Type type)
        {
            return !type.IsNested && !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false);
        }

        private static TypeDefinition FindDefinition(MetadataReader reader, Type type)
        {
            foreach (TypeDefinitionHandle handle in reader.TypeDefinitions)
            {
                TypeDefinition definition = reader.GetTypeDefinition(handle);
                if (string.Equals(reader.GetString(definition.Name), type.Name, StringComparison.Ordinal)
                    && string.Equals(reader.GetString(definition.Namespace), type.Namespace, StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            throw new InvalidOperationException("The type " + type.FullName + " was not found in its own assembly metadata.");
        }

        private static Dictionary<int, string> ForbiddenTokens(MetadataReader reader, string[] forbiddenNames)
        {
            Dictionary<int, string> tokens = new Dictionary<int, string>();
            foreach (TypeReferenceHandle handle in reader.TypeReferences)
            {
                TypeReference reference = reader.GetTypeReference(handle);
                string name = reader.GetString(reference.Name);
                if (Array.IndexOf(forbiddenNames, name) >= 0)
                {
                    tokens[MetadataTokens.GetToken(handle)] = name;
                }
            }

            foreach (MemberReferenceHandle handle in reader.MemberReferences)
            {
                MemberReference reference = reader.GetMemberReference(handle);
                TypeReferenceHandle parent = reference.Parent.Kind == HandleKind.TypeReference ? (TypeReferenceHandle)reference.Parent : default;
                if (parent.IsNil)
                {
                    continue;
                }

                string name = reader.GetString(reader.GetTypeReference(parent).Name);
                if (Array.IndexOf(forbiddenNames, name) >= 0)
                {
                    tokens[MetadataTokens.GetToken(handle)] = name;
                }
            }

            return tokens;
        }
    }
}
