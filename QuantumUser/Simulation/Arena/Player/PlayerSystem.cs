using System;
using Photon.Deterministic;
using Quantum;
using Quantum.Collections;
using Quantum.Addons.Skills;

namespace SkillsArena
{
    public unsafe class PlayerSystem : SystemMainThreadFilter<PlayerSystem.Filter>, ISignalOnPlayerAdded, ISignalOnPlayerConnected, ISignalOnPlayerDisconnected, ISignalDeath
    {
        private static readonly FP SkillQueueWindow = FP._0_20;
        private static readonly FP FallHeight       = -10;

        public struct Filter
        {
            public EntityRef    Entity;
            public Transform3D* Transform;
            public PlayerData*  PlayerData;
            public Skills*      Skills;
        }

        public override void OnInit(Frame frame)
        {
            CheckRegisteredCommands(frame);
        }

        public override void Update(Frame frame, ref Filter filter)
        {
            if (filter.Transform->Position.Y < FallHeight)
            {
                SpawnPoints.Respawn(frame, filter.Entity);
            }

            if (frame.Unsafe.TryGetPointer(filter.Entity, out Attributes* attributes) && attributes->IsAlive == false)
                return;

            int commandCount = frame.GetPlayerCommandCount(filter.PlayerData->Player);
            for (int i = 0; i < commandCount; ++i)
            {
                DeterministicCommand command = frame.GetPlayerCommand(filter.PlayerData->Player, i);

                if (command is ActivateSkillCommand activateCommand)
                {
                    ActivateSkill(frame, filter.Skills, filter.PlayerData, activateCommand);
                }
                else if (command is DeactivateSkillCommand deactivateCommand)
                {
                    DeactivateSkill(frame, filter.Skills, filter.PlayerData, deactivateCommand);
                }
                else if (command is ReplaceSkillCommand replaceCommand)
                {
                    ReplaceSkill(frame, filter.Skills, replaceCommand);
                }
            }

            SkillRef pressedSkill = GetPressedSkill(frame, filter.PlayerData, false);
            if (pressedSkill.IsValid)
            {
                ActivateSkill(frame, filter.Skills, filter.PlayerData, pressedSkill, default);
            }

            UpdateSkillQueue(frame, filter.Skills, filter.PlayerData);
        }

        void ISignalOnPlayerAdded.OnPlayerAdded(Frame frame, PlayerRef player, bool firstTime)
        {
            CreatePlayer(frame, player);
        }

        void ISignalOnPlayerConnected.OnPlayerConnected(Frame frame, PlayerRef player)
        {
            CreatePlayer(frame, player);
        }

        void ISignalOnPlayerDisconnected.OnPlayerDisconnected(Frame frame, PlayerRef player)
        {
            EntityRef entity = FindPlayerEntity(frame, player);
            if (entity.IsValid)
            {
                frame.Destroy(entity);
            }
        }

        void ISignalDeath.Death(Frame frame, EntityRef entity, SourceRef source, EntityRef owner)
        {
            if (frame.Unsafe.TryGetPointer(entity, out Skills* skills))
            {
                skills->DeactivateAllSkills(frame, SkillResult.Interrupted);
            }

            if (frame.Unsafe.TryGetPointer(entity, out PlayerData* playerData))
            {
                playerData->LastInputSkill = default;

                ClearSkillQueue(playerData);
            }
        }

        private static void CreatePlayer(Frame frame, PlayerRef player)
        {
            RuntimePlayer runtimePlayer = frame.GetPlayerData(player);
            if (runtimePlayer == null || runtimePlayer.PlayerAvatar.IsValid == false || FindPlayerEntity(frame, player).IsValid)
                return;

            FP        angle        = FP.Pi * 2 * (int)player / 8;
            FPVector3 position     = new FPVector3(FPMath.Cos(angle) * 6, 0, FPMath.Sin(angle) * 6);
            EntityRef playerEntity = frame.Create(runtimePlayer.PlayerAvatar);

            frame.Unsafe.GetPointer<Transform3D>(playerEntity)->Position = position;

            frame.Add<PlayerData>(playerEntity);
            frame.Unsafe.GetPointer<PlayerData>(playerEntity)->Player = player;

            SpawnPoints.Respawn(frame, playerEntity);
        }

        private static EntityRef FindPlayerEntity(Frame frame, PlayerRef player)
        {
            ComponentFilter<PlayerData> filter = frame.Filter<PlayerData>();

            while (filter.NextUnsafe(out EntityRef entity, out PlayerData* playerData))
            {
                if (playerData->Player == player)
                    return entity;
            }

            return EntityRef.None;
        }

        private static SkillRef GetPressedSkill(Frame frame, PlayerData* playerData, bool allowInputRepeating)
        {
            if (allowInputRepeating == false && (frame.GetPlayerInputFlags(playerData->Player) & DeterministicInputFlags.ReplacedByServer) != 0)
                return default;

            Input*   input     = frame.GetPlayerInput(playerData->Player);
            SkillRef lastSkill = playerData->LastInputSkill;

            playerData->LastInputSkill = input->UseSkill;

            return (input->UseSkill != lastSkill) ? input->UseSkill : default;
        }

        private static void ActivateSkill(Frame frame, Skills* skills, PlayerData* playerData, SkillRef skillRef, FPVector3 skillAimPosition)
        {
            if (skills->HasSkill(frame, skillRef) == false)
                return;

            ClearSkillQueue(playerData);

            if (skillAimPosition != default)
            {
                SkillAim* skillAim = skills->GetOrAddSkillData<SkillAim>(frame, skillRef);
                skillAim->Position = skillAimPosition;
            }

            SkillResult canActivate = skills->CanActivateSkill(frame, skillRef);
            if (canActivate)
            {
                canActivate = skills->ActivateSkill(frame, skillRef);
            }
            else if (GetRemainingBlockTime(frame, skills, playerData, skillRef, canActivate) > SkillQueueWindow)
            {
                skills->ActivateSkill(frame, skillRef);
                return;
            }

            if (canActivate == false)
            {
                playerData->QueuedSkill     = skillRef;
                playerData->QueuedSkillAim  = skillAimPosition;
                playerData->QueuedSkillTime = SkillQueueWindow;
            }
        }

        private static void ActivateSkill(Frame frame, Skills* skills, PlayerData* playerData, ActivateSkillCommand command)
        {
            ActivateSkill(frame, skills, playerData, command.Skill, command.Position);
        }

        private static void DeactivateSkill(Frame frame, Skills* skills, PlayerData* playerData, DeactivateSkillCommand command)
        {
            ClearSkillQueue(playerData);

            if (skills->TryGetSkill(frame, command.Skill, out Skill* skill) == false || skill->IsStance)
                return;

            skills->DeactivateSkill(frame, command.Skill, SkillResult.Canceled);
        }

        private static void ReplaceSkill(Frame frame, Skills* skills, ReplaceSkillCommand command)
        {
            SkillConfig config = frame.FindAsset(command.Config);
            if (config == null || config.IsStance)
                return;

            if (skills->HasSkill(frame, command.Config.Id))
                return;

            if (skills->TryGetSkill(frame, command.Skill, out Skill* current) == false || current->IsStance)
                return;

            skills->DeactivateSkill(frame, command.Skill, SkillResult.Canceled);
            skills->ReplaceSkill(frame, command.Skill, command.Config.Id);
        }

        private static void UpdateSkillQueue(Frame frame, Skills* skills, PlayerData* playerData)
        {
            SkillRef queuedSkill = playerData->QueuedSkill;
            if (queuedSkill.IsValid == false)
                return;

            if (skills->HasSkill(frame, queuedSkill) == false)
            {
                ClearSkillQueue(playerData);
                return;
            }

            playerData->QueuedSkillTime = FPMath.Max(0, playerData->QueuedSkillTime - frame.DeltaTime);
            if (playerData->QueuedSkillTime > 0 && skills->CanActivateSkill(frame, queuedSkill) == false)
                return;

            if (playerData->QueuedSkillAim != default)
            {
                SkillAim* skillAim = skills->GetOrAddSkillData<SkillAim>(frame, queuedSkill);
                skillAim->Position = playerData->QueuedSkillAim;
            }

            ClearSkillQueue(playerData);

            skills->ActivateSkill(frame, queuedSkill);
        }

        private static void ClearSkillQueue(PlayerData* playerData)
        {
            playerData->QueuedSkill     = default;
            playerData->QueuedSkillAim  = default;
            playerData->QueuedSkillTime = default;
        }

        private static FP GetRemainingBlockTime(Frame frame, Skills* skills, PlayerData* playerData, SkillRef skillRef, SkillResult activationResult)
        {
            if (skills->TryGetSkill(frame, skillRef, out Skill* skill) == false)
                return FP.UseableMax;

            FP remainingTime;

            switch ((int)activationResult)
            {
                case SkillResult.NotReady:         remainingTime = GetRemainingActiveTime(frame, skill);               break;
                case SkillResult.BlockedByGroup:   remainingTime = GetRemainingGroupTime(frame, skills, skill->Group); break;
                case SkillResult.OnCooldown:       remainingTime = 0;                                                  break;
                case SkillResult.NoCharges:        remainingTime = 0;                                                  break;
                case SkillResult.OnGlobalCooldown: remainingTime = 0;                                                  break;
                case SkillResult.NotStationary:    return IsMoving(frame, playerData) ? FP.UseableMax : 0;
                default:                           return FP.UseableMax;
            }

            return FPMath.Max(remainingTime, GetRemainingCooldownTime(skills, skill));
        }

        private static FP GetRemainingCooldownTime(Skills* skills, Skill* skill)
        {
            FP remainingTime = (skill->State == ESkillState.Activating) ? (skill->StateDuration - skill->StateTime + skill->Cooldown) : skill->RemainingCooldown;

            if (skill->HasCharges == false)
            {
                remainingTime = FPMath.Max(remainingTime, (skill->RechargeTime > 0) ? (skill->RechargeTime - skill->ChargeTime) : FP.UseableMax);
            }

            if (skill->UseGlobalCooldown)
            {
                remainingTime = FPMath.Max(remainingTime, skills->GlobalCooldown);
            }

            return remainingTime;
        }

        private static bool IsMoving(Frame frame, PlayerData* playerData)
        {
            Input* input = frame.GetPlayerInput(playerData->Player);
            return input != null && input->MoveDirection != default;
        }

        private static FP GetRemainingGroupTime(Frame frame, Skills* skills, int group)
        {
            FP remainingTime = 0;

            QList<Skill> activeSkills = frame.ResolveList(skills->Active);
            for (int i = 0, count = activeSkills.Count; i < count; ++i)
            {
                Skill* skill = activeSkills.GetPointer(i);
                if (skill->IsDestroyed || skill->Group != group)
                    continue;
                if (skill->State != ESkillState.Activating && skill->State != ESkillState.Active)
                    continue;

                remainingTime = FPMath.Max(remainingTime, GetRemainingActiveTime(frame, skill));
            }

            return remainingTime;
        }

        private static FP GetRemainingActiveTime(Frame frame, Skill* skill)
        {
            if (skill->StateDuration < 0)
                return FP.UseableMax;

            FP remainingTime = skill->StateDuration - skill->StateTime;

            if (skill->State == ESkillState.Activating)
            {
                SkillConfig config = frame.FindAsset<SkillConfig>(skill->Config);
                if (ReferenceEquals(config, null) || config.Duration < 0)
                    return FP.UseableMax;

                remainingTime += config.Duration;
            }

            return remainingTime;
        }

        private static void CheckRegisteredCommands(Frame frame)
        {
            IDeterministicCommandFactory[] factories = DeterministicCommandSetup.GetCommandFactories(frame.RuntimeConfig, frame.SimulationConfig);

            CheckRegisteredCommand(factories, typeof(ActivateSkillCommand));
            CheckRegisteredCommand(factories, typeof(DeactivateSkillCommand));
            CheckRegisteredCommand(factories, typeof(ReplaceSkillCommand));
        }

        private static void CheckRegisteredCommand(IDeterministicCommandFactory[] factories, Type commandType)
        {
            for (int i = 0; i < factories.Length; ++i)
            {
                if (factories[i].CommandType == commandType)
                    return;
            }

            Log.Error($"Quantum Skills Arena: Command {commandType.Name} is not registered. Call RegisterArenaCommands() from your partial AddCommandFactoriesUser() implementation or uncomment it in CommandSetup.Arena.cs. Otherwise some skills won't work as expected.");
        }
    }
}
