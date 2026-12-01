#include "Island/IslandWorld.h"
#include "CatnightRules/Board.h"
#include "Components/BoxComponent.h"
#include "Components/HierarchicalInstancedStaticMeshComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "ProceduralMeshComponent.h"
#include "PhysicsEngine/BodySetup.h"
#include "Ui/CatnightUi.h"
#include "Ui/HallSettings.h"

namespace
{
    float DistanceToSegment(FVector2D P,FVector2D A,FVector2D B)
    {
        const FVector2D D=B-A;
        return FVector2D::Distance(P,A+D*FMath::Clamp(FVector2D::DotProduct(P-A,D)/FMath::Max(1.,D.SizeSquared()),0.,1.));
    }
}
FVector2D ACatnightIsland::CoastPoint(FVector2D P) const { return FVector2D(CoastAnchorLocal)+P.GetRotated(CoastYaw); }
FVector2D ACatnightIsland::CoastLocal(FVector2D P) const { return (P-FVector2D(CoastAnchorLocal)).GetRotated(-CoastYaw); }
FVector ACatnightIsland::CoastalPoint(FVector2D P,float Lift) const
{
    const FVector2D Q=CoastPoint(P); return GetActorLocation()+FVector(Q,SurfaceHeight(Q)+Lift);
}
float ACatnightIsland::EntryYaw() const { return CoastYaw+40.f; }
TArray<FVector> ACatnightIsland::CoastalWalkRoute() const
{
    TArray<FVector> Result;
    for(FVector2D P:CoastWalk) Result.Add(GetActorLocation()+FVector(P,SurfaceHeight(P)+100));
    return Result;
}
float ACatnightIsland::CoastWeight(FVector2D P) const
{
    if(!bCoastReady) return 0;
    const FVector2D Q=(CoastLocal(P)-FVector2D(0,1400))/FVector2D(6200,6800);
    return 1.f-FMath::SmoothStep(.65f,1.f,static_cast<float>(Q.Size()));
}
float ACatnightIsland::CoastRelief(FVector2D P) const
{
    const FVector2D Q=CoastLocal(P);
    return 1000.f*(1.f-FMath::SmoothStep(600.f,2700.f,static_cast<float>(FVector2D::Distance(Q,CoastHillLocal))));
}
float ACatnightIsland::CoastPathDistance(FVector2D P) const
{
    float Best=BIG_NUMBER;
    for(const auto& S:CoastPaths) Best=FMath::Min(Best,DistanceToSegment(P,S.Key,S.Value));
    return Best;
}
bool ACatnightIsland::CoastClearSite(FVector2D P,float Radius) const
{
    if(CoastDistance(P)>-1000.f-Radius || TrailDistance(P)<Radius+400.f || MountainPathDistance(P)<Radius+280.f) return false;
    for(FVector2D V:Vertices) if(FVector2D::Distance(P,V)<Radius+1100.f) return false;
    for(FVector2D C:Centers) if(FVector2D::Distance(P,C)<Radius+1700.f) return false;
    for(FVector2D C:CoastHouses) if(FVector2D::Distance(P,C)<Radius+1100.f) return false;
    return true;
}
void ACatnightIsland::PlanCoast()
{
    bCoastReady=false;CoastHouses.Empty();CoastPaths.Empty();CoastPiers.Empty();CoastWalk.Empty();
    int32 Pick=INDEX_NONE,Score=-1;
    for(int32 H=0;H<Centers.Num();H++) {
        if(catnight::GetTopology().hexNeighbors[H].size()==6) continue;
        const auto T=BoardData.hexes[H].terrain;
        const int32 S=T==catnight::Terrain::Moors?4:T==catnight::Terrain::Witchwood?3:T==catnight::Terrain::Fields?2:1;
        if(S>Score){Pick=H;Score=S;}
    }
    if(Pick==INDEX_NONE) return;
    const FVector2D Out=Centers[Pick].GetSafeNormal();
    float Low=0,High=TileRadius*3.f;
    for(int32 I=0;I<24;I++) {
        const float Mid=(Low+High)*.5f;
        if(CoastDistance(Centers[Pick]+Out*Mid)<0) Low=Mid;else High=Mid;
    }
    const FVector2D In=-Out,Right(In.Y,-In.X);
    CoastAnchorLocal=FVector(Centers[Pick]+Out*((Low+High)*.5f-4000.f),0);
    CoastYaw=FMath::RadiansToDegrees(FMath::Atan2(Right.Y,Right.X));bCoastReady=true;
    // Public cottages never occupy a legal player building/road corridor or a biome hub.
    for(FVector2D Desired:{FVector2D(-2500,-800),FVector2D(2400,700),FVector2D(-3000,2700)}) {
        FVector2D Best=FVector2D::ZeroVector;float Cost=BIG_NUMBER;
        for(int32 Y=-2;Y<=4;Y++) for(int32 X=-5;X<=5;X++) {
            const FVector2D Local(X*800.f,Y*800.f),P=CoastPoint(Local);
            if(!CoastClearSite(P,650.f)) continue;
            const float New=static_cast<float>(FVector2D::DistSquared(Local,Desired));
            if(New<Cost){Cost=New;Best=P;}
        }
        if(Cost<BIG_NUMBER) CoastHouses.Add(Best);
    }
    // A reserved strategy road must not bisect the crest and turn the lookout into a valley.
    float HillCost=BIG_NUMBER;CoastHillLocal=FVector2D(3500,2500);
    for(int32 Y=1600;Y<=4200;Y+=400) for(int32 X=2000;X<=4800;X+=400) {
        const FVector2D Local(X,Y),P=CoastPoint(Local);
        if(CoastDistance(P)>-2200 || TrailDistance(P)<1650 || MountainPathDistance(P)<800) continue;
        bool Clear=true;for(FVector2D H:CoastHouses) Clear &= FVector2D::Distance(P,H)>1500;
        const float D=static_cast<float>(FVector2D::DistSquared(Local,FVector2D(3500,2500)));
        if(Clear && D<HillCost){CoastHillLocal=Local;HillCost=D;}
    }
    const TArray<FVector2D> Spine={FVector2D(-1200,0),FVector2D(0,1000),FVector2D(2300,1800),
        CoastHillLocal+FVector2D(1200,-800),CoastHillLocal+FVector2D(1000,400),CoastHillLocal};
    for(FVector2D P:Spine) CoastWalk.Add(CoastPoint(P));
    for(int32 I=1;I<Spine.Num();I++) CoastPaths.Add({CoastPoint(Spine[I-1]),CoastPoint(Spine[I])});
    CoastPaths.Add({CoastPoint(FVector2D(0,1000)),CoastPoint(FVector2D(-800,-1800))});
    CoastPaths.Add({CoastPoint(FVector2D(-800,-1800)),CoastPoint(FVector2D(-2200,-3200))});
    CoastPaths.Add({CoastPoint(FVector2D(-800,-1800)),CoastPoint(FVector2D(-1400,-3200))});
    for(FVector2D House:CoastHouses) CoastPaths.Add({House,CoastPoint(FVector2D(0,1000))});
    // Connect the authored clearing back into the actual island network.
    CoastPaths.Add({CoastPoint(FVector2D(-1200,0)),Centers[Pick]});
    float WalkLength=0;for(int32 I=1;I<Spine.Num();I++) WalkLength+=static_cast<float>(FVector2D::Distance(Spine[I-1],Spine[I]));
    UE_LOG(LogTemp,Display,TEXT("COAST PLAN: anchor %s yaw %.2f, %d cottages, crest %s, route %.1f m"),*CoastAnchorLocal.ToString(),CoastYaw,CoastHouses.Num(),*CoastHillLocal.ToString(),WalkLength/100.f);
}
void ACatnightIsland::CoastModel(const TCHAR* Name,FVector2D P,float Yaw,bool Collision)
{
    auto* Model=Asset(TEXT("coast"),Name);if(!Model) return;
    auto* Mesh=NewObject<UStaticMeshComponent>(this);Mesh->SetupAttachment(RootComponent);Mesh->SetStaticMesh(Model);
    Mesh->SetRelativeLocation(FVector(P,SurfaceHeight(P)));Mesh->SetRelativeRotation(FRotator(0,Yaw,0));
    Mesh->SetCollisionProfileName(Collision?TEXT("BlockAll"):TEXT("NoCollision"));
    for(int32 I=0;I<Model->GetStaticMaterials().Num();I++) if(Model->GetStaticMaterials()[I].MaterialSlotName==TEXT("Foliage")) {
        auto* Wind=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Generated/Island/M_IslandCover"));
        if(Wind) {auto* Leaves=UMaterialInstanceDynamic::Create(Wind,this);
            Leaves->SetScalarParameterValue(TEXT("LeafTransmission"),.5f);
            Leaves->SetScalarParameterValue(TEXT("FadeStart"),85000.f);
            Leaves->SetScalarParameterValue(TEXT("FadeEnd"),90000.f);
            Leaves->SetScalarParameterValue(TEXT("WindStrength"),FHallSettings::Get().bReduceMotion?0.f:2.5f);Mesh->SetMaterial(I,Leaves);}
    }
    Mesh->ComponentTags.Add(FName(Name));Mesh->RegisterComponent();Parts.Add(Mesh);SceneryInstances++;
}
void ACatnightIsland::CoastPath(FVector2D A,FVector2D B)
{
    auto* Path=NewObject<UProceduralMeshComponent>(this);Path->SetupAttachment(RootComponent);
    const FVector2D Along=(B-A).GetSafeNormal(),Across(-Along.Y,Along.X);
    const int32 Steps=FMath::Max(1,FMath::CeilToInt(FVector2D::Distance(A,B)/90.f));
    TArray<FVector> V,N;TArray<int32> T;TArray<FVector2D> UV;TArray<FLinearColor> C;TArray<FProcMeshTangent> Tangents;
    constexpr int32 Columns=9;
    for(int32 I=0;I<=Steps;I++) for(int32 J=0;J<Columns;J++) {
        const float Side=(J-4)/4.f;
        const FVector2D P=FMath::Lerp(A,B,I/static_cast<float>(Steps))+Across*Side*(180.f+12.f*FMath::Sin(I*.7f));
        const FVector Normal=FVector(SurfaceHeight(P-FVector2D(20,0))-SurfaceHeight(P+FVector2D(20,0)),
            SurfaceHeight(P-FVector2D(0,20))-SurfaceHeight(P+FVector2D(0,20)),40).GetSafeNormal();
        V.Add(FVector(P,SurfaceHeight(P)+1.2f));N.Add(Normal);UV.Add(P/700.f);
        C.Add(FMath::Lerp(GroundColor(P,SurfaceHeight(P),Slope(P)),CatnightUi::Srgb(166,144,108),1.f-FMath::SmoothStep(.45f,1.f,FMath::Abs(Side))));
        Tangents.Add(FProcMeshTangent(Along.X,Along.Y,0));
    }
    for(int32 I=0;I<Steps;I++) for(int32 J=0;J<Columns-1;J++){const int32 K=I*Columns+J;T.Append({K,K+1,K+Columns,K+1,K+Columns+1,K+Columns});}
    Path->CreateMeshSection_LinearColor(0,V,T,N,UV,C,Tangents,false);
    Path->SetMaterial(0,LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Generated/Island/M_Ground")));
    Path->SetCollisionEnabled(ECollisionEnabled::NoCollision);Path->SetCastShadow(false);Path->RegisterComponent();Parts.Add(Path);
}
void ACatnightIsland::DressCoast()
{
    if(!bCoastReady) return;
    bDressingCoast=true;
    for(const auto& S:CoastPaths) CoastPath(S.Key,S.Value);
    if(auto* Stones=Group(TEXT("coast"),TEXT("PavingStone"))) {
        FRandomStream StoneRand(6147);
        for(const auto& S:CoastPaths) {
            const FVector2D Along=(S.Value-S.Key).GetSafeNormal(),Across(-Along.Y,Along.X);
            const int32 Count=FMath::FloorToInt(FVector2D::Distance(S.Key,S.Value)/65.f);
            for(int32 I=0;I<Count;I++) for(int32 Row=-1;Row<=1;Row++) {
                if(StoneRand.FRand()<.2f) continue;
                const FVector2D P=FMath::Lerp(S.Key,S.Value,(I+.5f)/Count)+Along*StoneRand.FRandRange(-22,22)+Across*(Row*75.f+StoneRand.FRandRange(-25,25));
                if(FVector2D::Distance(CoastLocal(P),FVector2D(0,1000))>3200 || Slope(P)>.3f) continue;
                bool Room=false;for(FVector2D H:CoastHouses) Room |= FVector2D::Distance(P,H)<500;
                if(Room) continue;
                const FVector N=FVector(SurfaceHeight(P-FVector2D(20,0))-SurfaceHeight(P+FVector2D(20,0)),
                    SurfaceHeight(P-FVector2D(0,20))-SurfaceHeight(P+FVector2D(0,20)),40).GetSafeNormal();
                const FQuat Rotation=FRotationMatrix::MakeFromZX(N,FVector(Along.GetRotated(StoneRand.FRandRange(-180,180)),0)).ToQuat();
                Stones->AddInstance(FTransform(Rotation,FVector(P,SurfaceHeight(P)+2),FVector(StoneRand.FRandRange(.85f,1.15f))));SceneryInstances++;
            }
        }
    }
    for(FVector2D P:CoastHouses) {
        const FVector2D Front=(CoastPoint(FVector2D(0,1000))-P).GetSafeNormal();
        const float Yaw=FMath::RadiansToDegrees(FMath::Atan2(Front.Y,Front.X));
        CoastModel(TEXT("CoastalCottage"),P,Yaw);
        Obstacles.Add({P,570.f});
        auto* Light=NewObject<UPointLightComponent>(this);Light->SetupAttachment(RootComponent);
        Light->SetRelativeLocation(FVector(P,SurfaceHeight(P)+230));Light->SetLightColor(FLinearColor(1,.68f,.34f));
        Light->SetIntensity(1800);Light->SetAttenuationRadius(650);Light->SetCastShadows(false);Light->RegisterComponent();Parts.Add(Light);
    }
    TArray<FVector2D> Trees;
    for(FVector2D Desired:{FVector2D(-2100,1200),FVector2D(-3400,500),FVector2D(1800,3400),FVector2D(700,4100),
        FVector2D(-3900,2800),FVector2D(-2800,4400),FVector2D(3400,800),FVector2D(4300,2900),
        FVector2D(1200,-1300),FVector2D(-3900,-1800),FVector2D(2000,4800),FVector2D(4200,-900)}) {
        FVector2D Best=FVector2D::ZeroVector;float Cost=BIG_NUMBER;
        for(int32 Y=-3;Y<=3;Y++) for(int32 X=-3;X<=3;X++) {
            const FVector2D P=CoastPoint(Desired+FVector2D(X,Y)*250.f);
            if(CoastDistance(P)>-1000 || TrailDistance(P)<530 || MountainPathDistance(P)<460 || CoastPathDistance(P)<410 || Slope(P)>.38f || FVector2D::Distance(CoastLocal(P),CoastHillLocal)<650) continue;
            bool Clear=true;
            for(FVector2D V:Vertices) Clear &= FVector2D::Distance(P,V)>1150;
            for(FVector2D C:Centers) Clear &= FVector2D::Distance(P,C)>850;
            for(FVector2D H:CoastHouses) Clear &= FVector2D::Distance(P,H)>1050;
            for(FVector2D T:Trees) Clear &= FVector2D::Distance(P,T)>1150;
            const float D=static_cast<float>(FVector2D::DistSquared(CoastLocal(P),Desired));
            if(Clear && D<Cost){Cost=D;Best=P;}
        }
        if(Cost<BIG_NUMBER) {
            CoastModel(Trees.Num()%4==2?TEXT("BlossomTree"):TEXT("HearthOak"),Best,CoastYaw+Trees.Num()*73.f,false);
            Solid(Best,80,310);Trees.Add(Best);
        }
    }
    FRandomStream Rand(31971);
    for(int32 I=0;I<16000;I++) {
        const FVector2D Local(Rand.FRandRange(-4800,4800),Rand.FRandRange(-3000,5800)),P=CoastPoint(Local);
        if(CoastWeight(P)<.3f || Bare(P) || Slope(P)>.55f) continue;
        bool NearHouse=false;for(FVector2D House:CoastHouses) NearHouse|=FVector2D::Distance(P,House)<750.f;
        if(NearHouse) continue;
        const int32 Kind=I%32;const float Yaw=Rand.FRand()*360;
        const FLinearColor Grass=CatnightUi::Srgb(Kind%2?108:128,Kind%2?142:154,Kind%2?51:64);
        if(Kind<25) Prop(TEXT("flora"),Kind<13?TEXT("GrassA"):TEXT("GrassB"),P,Rand.FRandRange(38,65),Yaw,0,&Grass);
        else Prop(TEXT("flora"),Kind<27?TEXT("Daisy"):Kind==27?TEXT("Poppy"):Kind<31?TEXT("Lavender"):TEXT("ShrubA"),P,Kind<31?Rand.FRandRange(32,58):Rand.FRandRange(65,100),Yaw);
    }
    // Low garden boundaries sit beside entrances, with a deliberate gap onto the village path.
    for(FVector2D H:CoastHouses) {
        const FVector2D Front=(CoastPoint(FVector2D(0,1000))-H).GetSafeNormal(),Right(-Front.Y,Front.X);
        const float Yaw=FMath::RadiansToDegrees(FMath::Atan2(Front.Y,Front.X));
        for(int32 Side:{-1,1}) for(int32 I=0;I<3;I++) {
            const FVector2D P=H+Front*(510+I*180.f)+Right*Side*520.f;
            if(TrailDistance(P)>400 && CoastPathDistance(P)>300) CoastModel(TEXT("StoneWall"),P,Yaw+90);
        }
    }
    UE_LOG(LogTemp,Display,TEXT("COAST DRESS: %d focal trees, %d open cottages"),Trees.Num(),CoastHouses.Num());
    Prop(TEXT("island"),TEXT("Waystone"),CoastPoint(CoastHillLocal+FVector2D(-650,250)),220,CoastYaw,90);
    // The sea-facing landing has two approaches, a shared head, and supports down to the bed.
    auto Timber=[&](FVector2D A,FVector2D B,float Width,float Z) {
        const FVector2D D=B-A;const float Yaw=FMath::RadiansToDegrees(FMath::Atan2(D.Y,D.X));
        auto* Mesh=NewObject<UStaticMeshComponent>(this);Mesh->SetupAttachment(RootComponent);
        Mesh->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cube.Cube")));
        Mesh->SetRelativeLocation(FVector((A+B)*.5f,Z-12));Mesh->SetRelativeRotation(FRotator(0,Yaw,0));
        Mesh->SetRelativeScale3D(FVector((D.Size()+40)/100.f,Width/100.f,.24f));
        auto* Mat=UMaterialInstanceDynamic::Create(LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Generated/Materials/M_Tint")),this);
        Mat->SetVectorParameterValue(TEXT("Color"),CatnightUi::Srgb(143,102,62));Mat->SetScalarParameterValue(TEXT("Roughness"),.9f);Mesh->SetMaterial(0,Mat);
        Mesh->SetVisibility(false);Mesh->SetCollisionProfileName(TEXT("BlockAll"));Mesh->RegisterComponent();Parts.Add(Mesh);Piers.Add({A,B});CoastPiers.Add({A,B});
        auto* Planks=NewObject<UInstancedStaticMeshComponent>(this);Planks->SetupAttachment(RootComponent);
        Planks->SetStaticMesh(Mesh->GetStaticMesh());Planks->SetMaterial(0,Mat);Planks->SetCollisionProfileName(TEXT("NoCollision"));Planks->RegisterComponent();Parts.Add(Planks);
        const int32 Boards=FMath::CeilToInt(D.Size()/34.f);const float Length=static_cast<float>(D.Size())/Boards;
        for(int32 I=0;I<Boards;I++) Planks->AddInstance(FTransform(FRotator(0,Yaw,0),FVector(FMath::Lerp(A,B,(I+.5f)/Boards),Z-8),FVector((Length-.5f)/100.f,Width/100.f,.16)));
        for(int32 Side:{-1,1}) Planks->AddInstance(FTransform(FRotator(0,Yaw,0),FVector((A+B)*.5f+FVector2D(-D.Y,D.X).GetSafeNormal()*Side*Width*.30f,Z-32),FVector(D.Size()/100.f,.2,.25)));
        for(float U=0;U<=1.f;U+=.2f) for(int32 Side:{-1,1}) {
            const FVector2D P=FMath::Lerp(A,B,U)+FVector2D(-D.Y,D.X).GetSafeNormal()*Side*Width*.42f;
            auto* Post=NewObject<UStaticMeshComponent>(this);Post->SetupAttachment(RootComponent);
            Post->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder")));
            const float Bottom=FMath::Min(-500.f,SurfaceHeight(P)-70.f);
            Post->SetRelativeLocation(FVector(P,(Z+65+Bottom)*.5f));Post->SetRelativeScale3D(FVector(.22,.22,(Z+65-Bottom)/100));
            Post->SetMaterial(0,Mat);Post->SetCollisionProfileName(TEXT("BlockAll"));Post->RegisterComponent();Parts.Add(Post);
        }
    };
    const FVector2D Start=CoastPoint(FVector2D(-2200,-3200));const float DeckZ=SurfaceHeight(Start)+8;
    for(float X:{-2200.f,-1400.f}) Timber(CoastPoint(FVector2D(X,-3200)),CoastPoint(FVector2D(X,-4800)),320,DeckZ);
    Timber(CoastPoint(FVector2D(-2200,-4800)),CoastPoint(FVector2D(-1400,-4800)),420,DeckZ);
    if(auto* Boat=Group(TEXT("village"),TEXT("Boat"))) {
        const float Scale=750.f/FMath::Max(1.f,static_cast<float>(Boat->GetStaticMesh()->GetBoundingBox().GetSize().Z));
        Boat->AddInstance(FTransform(FRotator(0,CoastYaw+30,0),FVector(CoastPoint(FVector2D(-1800,-5600)),-220.f),FVector(Scale)));SceneryInstances++;
    }
    for(int32 I=0;I<12;I++) {
        const FVector2D P=CoastPoint(FVector2D(-4400+I*780.f,-2850.f));
        if(CoastClearSite(P,230.f) && CoastPathDistance(P)>400.f) CoastModel(TEXT("SlateOutcrop"),P,CoastYaw+I*43);
    }
    bDressingCoast=false;
}
bool ACatnightIsland::ValidateCoast(FString& Report) const
{
    int32 Samples=0,Failures=0;
    for(const auto& S:CoastPaths) for(int32 I=0;I<=24;I++) {
        const FVector2D P=FMath::Lerp(S.Key,S.Value,I/24.f);
        if(CoastDistance(P)>500 || Slope(P)>.78f){Failures++;continue;}
        FHitResult Floor;const FVector Expected=GetActorLocation()+FVector(P,SurfaceHeight(P));Samples++;
        // Building entrances are tested separately; this checks actual open terrain support.
        bool InHouse=false;for(FVector2D H:CoastHouses) InHouse|=FVector2D::Distance(P,H)<650.f;
        if(InHouse) continue;
        if(!GetWorld()->LineTraceSingleByChannel(Floor,Expected+FVector(0,0,200),Expected-FVector(0,0,400),ECC_Visibility)
            || FMath::Abs(Floor.ImpactPoint.Z-Expected.Z)>12 || Floor.ImpactNormal.Z<.72f) Failures++;
    }
    for(const auto& Part:Parts) {
        const auto* House=Cast<UStaticMeshComponent>(Part);
        if(!House || !House->ComponentTags.Contains(TEXT("CoastalCottage"))) continue;
        const FVector Base=House->GetComponentLocation(),Front=House->GetForwardVector();
        FHitResult Hit;
        const bool Blocked=GetWorld()->SweepSingleByChannel(Hit,Base+Front*520+FVector(0,0,124),Base+Front*80+FVector(0,0,124),FQuat::Identity,ECC_Pawn,FCollisionShape::MakeCapsule(34,94));
        Samples++;
        FHitResult RoomFloor,Wall;
        Samples+=2;
        if(!GetWorld()->LineTraceSingleByChannel(RoomFloor,Base+FVector(0,0,100),Base-FVector(0,0,100),ECC_Visibility)
            || RoomFloor.GetComponent()!=House || FMath::Abs(RoomFloor.ImpactPoint.Z-Base.Z-28)>5) {
            Failures++;UE_LOG(LogTemp,Warning,TEXT("COAST ROOM: floor %s delta %.2f, body flag %d"),*GetNameSafe(RoomFloor.GetComponent()),RoomFloor.ImpactPoint.Z-Base.Z,static_cast<int32>(House->GetStaticMesh()->GetBodySetup()->CollisionTraceFlag));
        }
        if(!GetWorld()->SweepSingleByChannel(Wall,Base+House->GetRightVector()*650+FVector(0,0,124),Base+FVector(0,0,124),FQuat::Identity,ECC_Pawn,FCollisionShape::MakeCapsule(34,94))
            || Wall.GetComponent()!=House) {Failures++;UE_LOG(LogTemp,Warning,TEXT("COAST WALL: %s"),*GetNameSafe(Wall.GetComponent()));}
        if(Blocked) {Failures++;UE_LOG(LogTemp,Warning,TEXT("COAST DOOR blocked: %s at %s normal %s"),*GetNameSafe(Hit.GetComponent()),*Hit.ImpactPoint.ToString(),*Hit.ImpactNormal.ToString());}
    }
    Report=FString::Printf(TEXT("COAST SUPPORT: %d samples, %d failures, %d open-shell cottages"),Samples,Failures,CoastHouses.Num());
    return bCoastReady && CoastHouses.Num()>0 && Samples>0 && Failures==0;
}
