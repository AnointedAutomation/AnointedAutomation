const fs=require('fs');
const p='dotnet/AnointedAutomation.ETL.Recipes/RecipeRunner.cs';
let s=fs.readFileSync(p,'utf8');
function rep(a,b){ if(!s.includes(a)) throw new Error('NF '+a.slice(0,60)); s=s.replace(a,b); }

const start=s.indexOf('        private async Task<RecipeRun> ExecuteAsync(');
const end=s.indexOf('        private LoadedInputs LoadInputs(', start);
if(start<0||end<0) throw new Error('bounds');
const neu=`        private async Task<RecipeRun> ExecuteAsync(
            RecipeRunRequest request,
            RecipeMode mode,
            RecipeApproval? approval,
            RecipeGrant? grant,
            CancellationToken cancellationToken)
        {
            RecipeDefinition definition = library.Find(request.RecipeId);
            EnsureVersionMatches(request, definition.Spec);
            RecipeParameters parameters = new RecipeParameters(definition.Spec, request.Parameters);
            LoadedInputs loaded = LoadInputs(definition, request);
            string planFingerprint = ComputePlanFingerprint(definition.Spec, loaded.Fingerprints, parameters.Values);
            (string? sinceUtc, bool incremental) = ResolveIncremental(request, definition.Spec, planFingerprint);
            RecipeExecutionResult execution = await RunRecipeAsync(definition, loaded, parameters, sinceUtc, incremental, cancellationToken).ConfigureAwait(false);
            ValidateExecution(definition.Spec, execution);
            RecipeResult result = new RecipeResult(
                definition.Spec,
                definition.Spec.ComputeHash(),
                planFingerprint,
                parameters.Values,
                loaded.Fingerprints,
                execution.Outputs,
                execution.Counts,
                execution.Watermark,
                incremental,
                sinceUtc);
            if (mode != RecipeMode.Apply)
            {
                return CreateReadOnlyRun(mode, definition.Spec, request, loaded.Paths, result);
            }

            AuthorizeApply(approval, grant, result, loaded);
            await WriteOutputsAsync(definition.Spec, request, loaded.Paths, result, cancellationToken).ConfigureAwait(false);
            VerifyOrThrow(definition.Spec, result, request);
            PersistIncremental(request, definition.Spec, planFingerprint, incremental, result);
            return new RecipeRun(result, RecipeMode.Apply, true, Array.Empty<string>());
        }

        private static void AuthorizeApply(
            RecipeApproval? approval,
            RecipeGrant? grant,
            RecipeResult result,
            LoadedInputs loaded)
        {
            if (approval == null && grant == null)
            {
                throw new RecipeApprovalException("Applying a recipe requires an exact approval or a bounded grant.");
            }

            if (approval != null)
            {
                approval.EnsureMatches(result);
            }
            else
            {
                grant!.EnsureAllows(result, loaded.Tables.Values.Sum(table => table.Count));
            }
        }

        private static RecipeRun CreateReadOnlyRun(
            RecipeMode mode,
            RecipeSpec spec,
            RecipeRunRequest request,
            Dictionary<string, string> inputPaths,
            RecipeResult result)
        {
            if (mode == RecipeMode.DryRun)
            {
                EnsureOutputsDoNotOverlapInputs(spec, request, inputPaths);
            }

            return new RecipeRun(result, mode, false, Array.Empty<string>());
        }

        private static void EnsureVersionMatches(RecipeRunRequest request, RecipeSpec spec)
        {
            if (request.RecipeVersion != null && !string.Equals(request.RecipeVersion, spec.Version, StringComparison.Ordinal))
            {
                throw new RecipeInputException("The request version '" + request.RecipeVersion + "' does not match recipe '" + spec.Id + "' version '" + spec.Version + "'.");
            }
        }

        private static void PersistIncremental(
            RecipeRunRequest request,
            RecipeSpec spec,
            string planFingerprint,
            bool incremental,
            RecipeResult result)
        {
            if (!incremental)
            {
                return;
            }

            if (result.Watermark == null)
            {
                throw new RecipeStateException("The recipe did not produce a watermark, so incremental state cannot be persisted.");
            }

            new RecipeIncrementalState(
                spec.Id,
                spec.Version,
                planFingerprint,
                DateTimeOffset.UtcNow,
                result.Watermark).Save(request.IncrementalStatePath!);
        }

        private static (string? SinceUtc, bool Incremental) ResolveIncremental(
            RecipeRunRequest request,
            RecipeSpec spec,
            string planFingerprint)
        {
            if (!request.Incremental)
            {
                return (null, false);
            }

            if (string.IsNullOrWhiteSpace(request.IncrementalStatePath))
            {
                throw new RecipeStateException("An incremental run needs an incrementalStatePath.");
            }

            if (!File.Exists(request.IncrementalStatePath))
            {
                return (null, false);
            }

            RecipeIncrementalState state = RecipeIncrementalState.Load(request.IncrementalStatePath);
            if (!string.Equals(state.RecipeId, spec.Id, StringComparison.Ordinal) ||
                !string.Equals(state.Version, spec.Version, StringComparison.Ordinal) ||
                !string.Equals(state.PlanFingerprint, planFingerprint, StringComparison.Ordinal))
            {
                throw new RecipeStateException("The incremental state is stale for this recipe, version or plan; run a full preview and apply with approval.");
            }

            return (state.Watermark, true);
        }

        private static async Task<RecipeExecutionResult> RunRecipeAsync(
            RecipeDefinition definition,
            LoadedInputs loaded,
            RecipeParameters parameters,
            string? sinceUtc,
            bool incremental,
            CancellationToken cancellationToken)
        {
            RecipeExecutionContext context = new RecipeExecutionContext(
                definition.Spec,
                loaded.Tables,
                parameters,
                sinceUtc,
                incremental,
                cancellationToken);
            return await definition.Recipe.ExecuteAsync(context, cancellationToken).ConfigureAwait(false);
        }

        private static void VerifyOrThrow(RecipeSpec spec, RecipeResult result, RecipeRunRequest request)
        {
            List<string> issues = VerifyWrittenOutputs(spec, result, request);
            if (issues.Count > 0)
            {
                throw new RecipeManifestException("The written outputs do not match the manifest: " + string.Join("; ", issues));
            }
        }

        private static async Task WriteOutputsAsync(
            RecipeSpec spec,
            RecipeRunRequest request,
            Dictionary<string, string> inputPaths,
            RecipeResult result,
            CancellationToken cancellationToken)
        {
            EnsureOutputsDoNotOverlapInputs(spec, request, inputPaths);
            foreach (RecipeOutput output in spec.Outputs)
            {
                string path = ResolveOutputPath(output, request);
                EnsureWritableParent(path);
                Table table = Table.FromRows(output.Columns, result.Outputs[output.Id]);
                string text = string.Equals(output.Kind, "csv", StringComparison.Ordinal) ? table.ToCsv() : table.ToJson();
                string temporary = path + ".tmp";
                await File.WriteAllTextAsync(temporary, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
                File.Move(temporary, path, true);
            }
        }

`;
s=s.slice(0,start)+neu+s.slice(end);
fs.writeFileSync(p,s);
console.log('ok');
