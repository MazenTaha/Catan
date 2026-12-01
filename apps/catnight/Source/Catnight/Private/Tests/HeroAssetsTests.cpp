#include "Misc/AutomationTest.h"
#include "Animation/AnimSequence.h"
#include "Animation/Skeleton.h"
#include "Engine/SkeletalMesh.h"
#if WITH_EDITOR
#include "AssetCompilingManager.h"
#include "Rendering/SkeletalMeshRenderData.h"
#include "Rendering/SkeletalMeshLODRenderData.h"
#endif

#if WITH_DEV_AUTOMATION_TESTS
IMPLEMENT_SIMPLE_AUTOMATION_TEST(FCatnightHeroAssetsTest, "Catnight.Hero.Assets",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)

namespace
{
	FTransform At(UAnimSequence* Clip, FName Name, float Time)
	{
		const FReferenceSkeleton& Ref = Clip->GetSkeleton()->GetReferenceSkeleton();
		FTransform Result = FTransform::Identity;
		for (int32 I = Ref.FindBoneIndex(Name); I != INDEX_NONE; I = Ref.GetParentIndex(I))
		{
			FTransform Local;
			Clip->GetBoneTransform(Local, FSkeletonPoseBoneIndex(I), FAnimExtractContext(Time, false), false);
			Result = Result * Local;
		}
		return Result;
	}
}

bool FCatnightHeroAssetsTest::RunTest(const FString& Parameters)
{
	int32 Checked = 0;
	for (const FString Family : {FString(TEXT("Knight")), FString(TEXT("Horse"))})
	{
		const bool Horse = Family == TEXT("Horse");
		auto* Mesh = LoadObject<USkeletalMesh>(nullptr, *FString::Printf(TEXT("/Game/Generated/Heroes/SK_%s"), *Family));
		if (!TestNotNull(TEXT("native skeletal mesh exists"), Mesh)) return false;
#if WITH_EDITOR
		UObject* MeshAssets[] = {Mesh};
		FAssetCompilingManager::Get().FinishCompilationForObjects(MeshAssets);
#endif
		TestTrue(TEXT("human-scale imported geometry"), Mesh->GetBounds().BoxExtent.Z > 70 && Mesh->GetBounds().BoxExtent.Z < 150);
		for (const auto& Material : Mesh->GetMaterials()) TestNotNull(TEXT("every hero material is bound"), Material.MaterialInterface.Get());
#if WITH_EDITOR
		if (Horse)
		{
			const auto* Render = Mesh->GetResourceForRendering();
			if (!TestTrue(TEXT("horse render geometry exists"), Render && !Render->LODRenderData.IsEmpty())) return false;
			const auto& Lod = Render->LODRenderData[0];
			bool HairFound = false;
			for (const auto& Section : Lod.RenderSections)
			{
				if (!Mesh->GetMaterials()[Section.MaterialIndex].MaterialSlotName.ToString().StartsWith(TEXT("Hair"))) continue;
				HairFound = true;
				FVector2f Min(FLT_MAX, FLT_MAX), Max(-FLT_MAX, -FLT_MAX);
				for (uint32 I = Section.BaseVertexIndex; I < Section.BaseVertexIndex + Section.NumVertices; I++)
				{
					const FVector2f UV = Lod.StaticVertexBuffers.StaticMeshVertexBuffer.GetVertexUV(I, 0);
					Min.X = FMath::Min(Min.X, UV.X); Min.Y = FMath::Min(Min.Y, UV.Y);
					Max.X = FMath::Max(Max.X, UV.X); Max.Y = FMath::Max(Max.Y, UV.Y);
				}
				TestTrue(TEXT("imported hair keeps strand UVs on channel zero"), Max.X - Min.X > .9f && Max.Y - Min.Y > .9f);
				AddInfo(FString::Printf(TEXT("Horse hair: %u triangles, UV0 (%.2f %.2f) to (%.2f %.2f)"), Section.NumTriangles, Min.X, Min.Y, Max.X, Max.Y));
			}
			TestTrue(TEXT("mane and tail render section exists"), HairFound);
		}
#endif
		for (FName Bone : Horse ? TArray<FName>{TEXT("Seat"), TEXT("BitL"), TEXT("BitR"), TEXT("Forward")}
			: TArray<FName>{TEXT("GripL"), TEXT("GripR"), TEXT("Scabbard"), TEXT("Forward")})
			TestTrue(TEXT("mount/hand anchors exist"), Mesh->GetRefSkeleton().FindBoneIndex(Bone) != INDEX_NONE);
        if(!Horse) for(FName Bone:{FName(TEXT("Cape")),FName(TEXT("Cape4"))}) TestEqual(TEXT("retired back cape is absent"),Mesh->GetRefSkeleton().FindBoneIndex(Bone),INDEX_NONE);
        else for(FName Bone:{FName(TEXT("ForearmFL")),FName(TEXT("ForearmFR")),FName(TEXT("GaskinHL")),FName(TEXT("GaskinHR"))})
            TestTrue(TEXT("anatomical leg articulation imported"),Mesh->GetRefSkeleton().FindBoneIndex(Bone)!=INDEX_NONE);
		const TArray<FString> Modes = Horse ? TArray<FString>{TEXT("Idle"), TEXT("Walk"), TEXT("Gallop")}
			: TArray<FString>{TEXT("Idle"), TEXT("Walk"), TEXT("Run"), TEXT("CrouchIdle"), TEXT("CrouchWalk"), TEXT("RideIdle"), TEXT("RideWalk"), TEXT("RideGallop")};
		for (const FString& Mode : Modes)
		{
			auto* Clip = LoadObject<UAnimSequence>(nullptr, *FString::Printf(TEXT("/Game/Generated/Heroes/A_%s_%s"), *Family, *Mode));
			if (!TestNotNull(TEXT("baked native animation exists"), Clip)) return false;
#if WITH_EDITOR
			// Cold loads can still be compressing. Sample the final clip, not transient build data.
			UObject* ClipAssets[] = {Clip};
			FAssetCompilingManager::Get().FinishCompilationForObjects(ClipAssets);
#endif
			TestEqual(TEXT("clip uses this mesh skeleton"), Clip->GetSkeleton(), Mesh->GetSkeleton());
			TestTrue(TEXT("non-empty clip"), Clip->GetPlayLength() >= .4f);
			if (Horse && Mode == TEXT("Idle"))
			{
				for (const FString Side : {FString(TEXT("FL")), FString(TEXT("FR"))})
					for (int32 I = 0; I < 20; I++)
					{
						const float T = Clip->GetPlayLength() * I / 20.f;
						const FVector Knee = At(Clip, FName(*(TEXT("Cannon") + Side)), T).GetLocation();
						const FVector Ankle = At(Clip, FName(*(TEXT("Pastern") + Side)), T).GetLocation();
						TestTrue(TEXT("standing foreleg cannon is vertical, not permanently bent"), FVector::Dist2D(Knee, Ankle) < 4.f);
					}
			}
			const FReferenceSkeleton& Ref = Clip->GetSkeleton()->GetReferenceSkeleton();
			for (int32 Bone = 0; Bone < Ref.GetNum(); Bone++)
			{
				const FName Name = Ref.GetBoneName(Bone);
				const FTransform First = At(Clip, Name, 0), Last = At(Clip, Name, Clip->GetPlayLength());
				TestTrue(FString::Printf(TEXT("%s/%s/%s loop closes (position delta %.4f cm, angle %.4f degrees)"),
					*Family, *Mode, *Name.ToString(), FVector::Distance(First.GetLocation(), Last.GetLocation()),
					FMath::RadiansToDegrees(First.GetRotation().AngularDistance(Last.GetRotation()))), First.Equals(Last, .05f));
				for (int32 Sample = 0; Sample < 12; Sample++)
					TestFalse(TEXT("finite bone transforms throughout clip"), At(Clip, Name, Clip->GetPlayLength() * Sample / 12.f).ContainsNaN());
			}
			// Imported feet are measured independently of the Blender authoring report.
			if (Mode == TEXT("Walk") || Mode == TEXT("Run") || Mode == TEXT("CrouchWalk") || Mode == TEXT("Gallop") || (!Horse && (Mode==TEXT("Idle") || Mode==TEXT("CrouchIdle"))))
			{
				const TArray<FName> Feet = Horse ? TArray<FName>{TEXT("PasternFL"), TEXT("PasternFR"), TEXT("PasternHL"), TEXT("PasternHR")}
					: TArray<FName>{TEXT("FootL"), TEXT("FootR")};
				for (FName Foot : Feet) for (int32 I = 0; I < 30; I++)
				{
					const float Height = At(Clip, Foot, Clip->GetPlayLength() * I / 30.f).GetLocation().Z;
					TestTrue(FString::Printf(TEXT("%s/%s/%s t%d height %.3f cm"), *Family, *Mode, *Foot.ToString(), I, Height), Height > (Horse ? 14.f : 7.f) && Height < 65.f);
					if (!Horse && (Mode == TEXT("Idle") || Mode == TEXT("CrouchIdle")))
						TestTrue(TEXT("standing and crouched idle keep both feet planted"), FMath::Abs(Height - 9.f) < 1.f);
				}
			}
            if(!Horse && (Mode==TEXT("Walk") || Mode==TEXT("Run") || Mode==TEXT("CrouchWalk"))) {
                float PelvisSum=0;
                for(int32 I=0;I<30;I++) {
                    const float T=Clip->GetPlayLength()*I/30.f;
                    const float Pelvis=At(Clip,TEXT("Hips"),T).GetLocation().Z; PelvisSum+=Pelvis;
                    TestTrue(TEXT("walk/run keep an upright, naturally supported pelvis"),Pelvis>(Mode==TEXT("Walk")?79.f:Mode==TEXT("Run")?71.f:55.f));
                    const FVector L=At(Clip,TEXT("FootL"),T).GetLocation(),R=At(Clip,TEXT("FootR"),T).GetLocation();
                    TestTrue(TEXT("feet keep their own lane"),FVector::Dist2D(L,R)>15.f);
                }
                if(Mode==TEXT("Walk")) TestTrue(TEXT("walking does not hold a permanent crouch"),PelvisSum/30.f>84.f);
            }
            if(!Horse && Mode.StartsWith(TEXT("Ride"))) {
                const int32 HipsIndex=Mesh->GetRefSkeleton().FindBoneIndex(TEXT("Hips"));
                FTransform ReferenceHips=FTransform::Identity;
                for(int32 B=HipsIndex;B!=INDEX_NONE;B=Mesh->GetRefSkeleton().GetParentIndex(B)) ReferenceHips=ReferenceHips*Mesh->GetRefSkeleton().GetRefBonePose()[B];
                const float ReferenceHeight=ReferenceHips.GetLocation().Z;
                for(int32 I=0;I<30;I++) TestTrue(TEXT("mounted hips preserve saddle reference"),FMath::Abs(At(Clip,TEXT("Hips"),Clip->GetPlayLength()*I/30.f).GetLocation().Z-ReferenceHeight)<.4f);
            }
			Checked++;
		}
	}
	AddInfo(FString::Printf(TEXT("HERO ASSETS %d native clips: scale, materials, anchors, finite loops and imported foot heights"), Checked));
	return !HasAnyErrors();
}
#endif
