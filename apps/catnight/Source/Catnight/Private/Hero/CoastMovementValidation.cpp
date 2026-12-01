// Functional route through the actual coastal floor, CharacterMovement and camera sweeps.
#include "Hero/HeroPawn.h"
#include "Island/IslandWorld.h"
#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "Engine/World.h"
#include "HAL/PlatformMisc.h"

void ACatnightHero::TickCoastValidation(float Dt)
{
    if(!ExplorationIsland.IsValid()) return;
    const auto Route=ExplorationIsland->CoastalWalkRoute();
    auto Check=[&](bool OK,const TCHAR* Why){ValidationChecks++;if(!OK && ValidationFailures++<12) UE_LOG(LogTemp,Error,TEXT("COAST MOVEMENT %d: %s"),ValidationStage,Why);};
    if(Route.Num()<2){Check(false,TEXT("coastal route exists"));FPlatformMisc::RequestExitWithStatus(false,1);return;}
    if(ValidationStage<0 || CoastTarget>=Route.Num()) {
        StopControls();SetSneak(false);
        if(bMounted) Check(ToggleMount(),TEXT("supported dismount"));
        ValidationStage++;
        if(ValidationStage>=5) {
            UE_LOG(LogTemp,Display,TEXT("COAST MOVEMENT %s: %d checks, %d failures, five walking/riding routes"),ValidationFailures?TEXT("FAILED"):TEXT("PASSED"),ValidationChecks,ValidationFailures);
            ReviewMode=TEXT("finished");FPlatformMisc::RequestExitWithStatus(false,ValidationFailures?1:0);return;
        }
        CoastTarget=1;ValidationTime=0;GetCharacterMovement()->StopMovementImmediately();
        SetActorLocation(Route[0]+FVector(0,0,80),false,nullptr,ETeleportType::TeleportPhysics);PreviousPosition=GetActorLocation();
        const FVector Direction=(Route[1]-Route[0]).GetSafeNormal2D();
        Parked=ValidationStage>=3?Route[0]+FVector(150,120,-100):Route[0]+FVector(-Direction.Y*550,Direction.X*550,-100);
        HorseBlocker->SetWorldLocation(Parked+FVector(20,0,105));
    }
    ValidationTime+=Dt;
    if(ValidationTime<.65f) return;
    if(ValidationStage>=3 && !bMounted) {
        if(GetCharacterMovement()->IsFalling() || bIsCrouched) return;
        if(!ToggleMount()){Check(false,TEXT("mount at the clearing"));FPlatformMisc::RequestExitWithStatus(false,1);return;}
    }
    SetSprint(ValidationStage==1 || ValidationStage==4);SetSneak(ValidationStage==2);
    const FVector Delta=Route[CoastTarget]-GetActorLocation();
    if(Delta.Size2D()<FMath::Max(65.f,DesiredSpeed()*Dt*1.6f)) {CoastTarget++;ValidationTime=0;return;}
    const FVector Direction=Delta.GetSafeNormal2D();Travel(Direction,1);
    if(auto* PC=Cast<APlayerController>(GetController())) PC->SetControlRotation(FRotator(-12,Direction.Rotation().Yaw,0));
    FCollisionQueryParams Query(SCENE_QUERY_STAT(CoastMovement),false,this);Query.AddIgnoredActor(ParkedCollision);
    FHitResult Floor;
    if(ValidationTime>1.f) {
        Check(GetCharacterMovement()->IsMovingOnGround(),TEXT("ground contact on the authored route"));
        Check(GetWorld()->LineTraceSingleByChannel(Floor,GetActorLocation(),GetActorLocation()-FVector(0,0,350),ECC_Visibility,Query),TEXT("physical floor below capsule"));
        if(Floor.bBlockingHit) Check(FMath::Abs(GetActorLocation().Z-GetCapsuleComponent()->GetScaledCapsuleHalfHeight()-Floor.ImpactPoint.Z)<32.f,TEXT("no large hover or penetration"));
        Check(!GetWorld()->OverlapBlockingTestByChannel(Camera->GetComponentLocation(),FQuat::Identity,ECC_Camera,FCollisionShape::MakeSphere(4),Query),TEXT("camera remains outside collision"));
        Check(!GetActorLocation().ContainsNaN() && !Camera->GetComponentLocation().ContainsNaN(),TEXT("finite transforms"));
    }
    const float Limit=static_cast<float>(FVector::Dist2D(Route[CoastTarget-1],Route[CoastTarget]))/DesiredSpeed()*3.f+8;
    if(ValidationTime>Limit) {Check(false,TEXT("route progress timed out"));FPlatformMisc::RequestExitWithStatus(false,1);ReviewMode=TEXT("finished");}
}
