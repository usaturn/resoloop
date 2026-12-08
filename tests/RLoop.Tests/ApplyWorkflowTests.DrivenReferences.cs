using RLoop.Core;

namespace RLoop.Tests;

public sealed partial class ApplyWorkflowTests
{
    private const string TextureAssetReference = "[FrooxEngine]FrooxEngine.AssetRef<[FrooxEngine]FrooxEngine.ITexture2D>";
    private const string TextureDriveReference = "[FrooxEngine]FrooxEngine.DriveRef<" + TextureAssetReference + ">";

    [Theory]
    [InlineData("fields")]
    [InlineData("initialFields")]
    public async Task StrictValidationRejectsDrivenStableReference(string receiverFields)
    {
        var document = DrivenTextureDocument(receiverFields);
        var client = new FakeResoniteClient(document);
        client.ReflectedMembers[("Test.Mux", "Target")] =
            new("Target", "reference", TextureDriveReference, null, TextureAssetReference);
        client.ReflectedMembers[("Test.Material", "Texture")] =
            new("Texture", "reference", TextureAssetReference, null, "[FrooxEngine]FrooxEngine.IAssetProvider<>");
        var service = new WorldService(client);
        var state = Path.Combine(_root, "strict-driven.state.json");

        Assert.True((await ApplyDocumentValidator.ValidateAsync(document)).Valid);
        var strict = await ApplyDocumentValidator.ValidateAsync(document, client);

        Assert.False(strict.Valid);
        var conflict = Assert.Single(strict.Issues, issue => issue.Code == "APPLY_DRIVEN_REFERENCE_CONFLICT");
        Assert.Equal("$.components[1].fields.Target", conflict.Path);
        Assert.Contains($"$.components[0].{receiverFields}.Texture", conflict.Message);
        Assert.Contains("mux.Target", conflict.Message);
        Assert.Contains("material.Texture", conflict.Message);
        var diffError = await Assert.ThrowsAsync<RLoopException>(() => service.PlanApplyAsync(document, new ApplyOptions(state)));
        var applyError = await Assert.ThrowsAsync<RLoopException>(() => service.ApplyAsync(document, new ApplyOptions(state)));
        Assert.Equal("APPLY_VALIDATION_FAILED", diffError.Code);
        Assert.Equal("APPLY_VALIDATION_FAILED", applyError.Code);
        Assert.Equal(0, client.Writes);
        Assert.Empty(client.Root.Children);
        Assert.False(File.Exists(state));
    }

    [Fact]
    public async Task StrictValidationAllowsUnknownWrapperAndScalarInitialFields()
    {
        var document = DrivenTextureDocument("initialFields");
        var client = new FakeResoniteClient(document);
        client.ReflectedMembers[("Test.Mux", "Target")] =
            new("Target", "reference", "[Other]Other.DriveRef<" + TextureAssetReference + ">", null, TextureAssetReference);
        client.ReflectedMembers[("Test.Material", "Texture")] =
            new("Texture", "reference", TextureAssetReference, null, "[FrooxEngine]FrooxEngine.IAssetProvider<>");

        Assert.True((await ApplyDocumentValidator.ValidateAsync(document, client)).Valid);

        // A confirmed drive of a scalar member does not conflict with a creation-time scalar default.
        var scalar = Document("scalar-drive", """
            [{"key":"target","type":"Test.Value","initialFields":{"Value":2}},
             {"key":"mux","type":"Test.Mux","fields":{"Target":"$member:target.Value"}}]
            """);
        var scalarClient = new FakeResoniteClient(scalar);
        scalarClient.ReflectedMembers[("Test.Mux", "Target")] =
            new("Target", "reference", "[FrooxEngine]FrooxEngine.FieldDrive<int>", null, "[FrooxEngine]FrooxEngine.IField<int>");
        Assert.True((await ApplyDocumentValidator.ValidateAsync(scalar, scalarClient)).Valid);
    }

    [Theory]
    [InlineData("fields")]
    [InlineData("initialFields")]
    public async Task RebindingDoesNotCreateComponentWhenRetainedReferenceChanged(string receiverFields)
    {
        var document = Document("rebind-driven", $$$"""
            [{"key":"material","type":"Test.Material","{{{receiverFields}}}":{"Target":"$component:atlas-0"}},
             {"key":"atlas-0","type":"Test.TextureA"},{"key":"atlas-1","type":"Test.TextureB"}]
            """);
        var client = new FakeResoniteClient(document);
        var service = new WorldService(client);
        var stateFile = Path.Combine(_root, "rebind-driven.state.json");
        var options = new ApplyOptions(stateFile);
        await service.ApplyAsync(document, options);
        var saved = ApplyStateStore.Load(stateFile, "rebind-driven");
        var material = saved.Components["material"].Id;
        var atlas1 = saved.Components["atlas-1"].Id;
        var slot = Assert.Single(client.Root.Children);
        var componentIds = slot.Components.Select(component => component.Id).ToArray();
        await client.SetComponentMemberAsync(material, "Target", atlas1);
        client.WorldSessionId = "next-world";
        client.ResetWriteCounts();
        var checkpoint = File.ReadAllBytes(stateFile);

        var diffError = await Assert.ThrowsAsync<RLoopException>(() => service.PlanApplyAsync(document, options));
        var applyError = await Assert.ThrowsAsync<RLoopException>(() => service.ApplyAsync(document, options));

        foreach (var error in new[] { diffError, applyError })
        {
            Assert.Equal("STABLE_COMPONENT_AMBIGUOUS", error.Code);
            Assert.Equal(material, error.Context["savedId"]);
            Assert.Contains("Target", Assert.IsType<string[]>(error.Context["members"]));
        }
        Assert.Equal(0, client.Writes);
        Assert.Equal(checkpoint, File.ReadAllBytes(stateFile));
        Assert.Equal(componentIds, slot.Components.Select(component => component.Id).ToArray());
        var live = slot.Components.Single(component => component.Id == material);
        Assert.Equal(atlas1, live.Members["Target"].TargetId);

        var updated = document with
        {
            Components = document.Components!.Select(component => component.Key == "material"
                ? component with { Fields = null, InitialFields = null }
                : component).ToArray()
        };
        Assert.Empty((await service.PlanApplyAsync(updated, options)).Changes);
        Assert.Equal(checkpoint, File.ReadAllBytes(stateFile));
        var recovered = await service.ApplyAsync(updated, options);
        Assert.Equal(0, recovered.ComponentsAdded);
        var refreshed = ApplyStateStore.Load(stateFile, "rebind-driven").Components["material"];
        Assert.Equal(material, refreshed.Id);
        Assert.Null(refreshed.ReferenceSelectors);
        Assert.Equal(live.Members["Target"].Id, (await service.ResolveStableReferenceAsync(stateFile, "$member:material.Target")).Id);
        await service.ApplyAsync(updated, options);
        Assert.Equal(0, client.Writes);
        Assert.Equal(atlas1, live.Members["Target"].TargetId);
    }

    [Fact]
    public async Task ComponentRelocationStopsOnSavedReferenceMismatch()
    {
        var manifest = Path.Combine(_root, "relocation.json");
        File.WriteAllText(manifest, """
            {"schemaVersion":"1","ownership":{"key":"move-driven"},"slot":{"key":"root","name":"Managed","parent":"Root"},
             "components":[{"key":"material","type":"Test.Material","initialFields":{"Target":"$component:atlas-0"}},
                           {"key":"atlas-0","type":"Test.TextureA"},{"key":"atlas-1","type":"Test.TextureB"}],
             "children":[{"slot":{"key":"destination","name":"Destination"}}]}
            """);
        var document = ApplyDocument.Load(manifest);
        var client = new FakeResoniteClient(document);
        var service = new WorldService(client);
        var stateFile = Path.Combine(_root, "move-driven.state.json");
        var options = new ApplyOptions(stateFile);
        await service.ApplyAsync(document, options);
        var saved = ApplyStateStore.Load(stateFile, "move-driven");
        var materialId = saved.Components["material"].Id;
        var currentTarget = saved.Components["atlas-1"].Id;
        await client.SetComponentMemberAsync(materialId, "Target", currentTarget);
        client.WorldSessionId = "next-world";
        client.ResetWriteCounts();
        var checkpoint = File.ReadAllBytes(stateFile);

        var material = document.Components!.Single(component => component.Key == "material");
        var moved = document with
        {
            Components = document.Components!.Where(component => component != material).ToArray(),
            Children = [Assert.Single(document.Children!) with { Components = [material] }]
        };
        var diffError = await Assert.ThrowsAsync<RLoopException>(() => service.PlanApplyAsync(moved, options));
        var applyError = await Assert.ThrowsAsync<RLoopException>(() => service.ApplyAsync(moved, options));

        foreach (var error in new[] { diffError, applyError })
        {
            Assert.Equal("STABLE_COMPONENT_AMBIGUOUS", error.Code);
            Assert.Equal("saved-reference-mismatch", error.Context["reason"]);
            Assert.Equal(materialId, error.Context["savedId"]);
            Assert.Contains("Target", Assert.IsType<string[]>(error.Context["members"]));
        }
        Assert.Equal(0, client.Writes);
        Assert.Equal(checkpoint, File.ReadAllBytes(stateFile));
        var root = Assert.Single(client.Root.Children);
        var original = Assert.Single(root.Components, component => component.Id == materialId);
        Assert.Equal(currentTarget, original.Members["Target"].TargetId);
        Assert.Empty(Assert.Single(root.Children).Components);
    }

    private ApplyDocument DrivenTextureDocument(string receiverFields) => Document("strict-driven", $$$"""
        [{"key":"material","type":"Test.Material","{{{receiverFields}}}":{"Texture":"$component:atlas"}},
         {"key":"mux","type":"Test.Mux","fields":{"Target":"$member:material.Texture"},"initialFields":{"Index":0}},
         {"key":"atlas","type":"Test.Texture"}]
        """);
}
