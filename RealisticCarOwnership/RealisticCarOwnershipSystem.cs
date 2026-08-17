using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Agents;
using Game.Buildings;
using Game.Citizens;
using Game.Common;
using Game.Debug;
using Game.Economy;
using Game.Input;
using Game.Modding;
using Game.Objects;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Serialization;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using System;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.UniversalDelegates;
using UnityEngine;

namespace RealisticCarOwnership
{

    public partial class RealisticCarOwnershipSystem : GameSystemBase
    {


        private ConsoleWindow console;


        private EntityQuery querry;

        public static ILog log = LogManager.GetLogger($"{nameof(RealisticCarOwnership)}").SetShowsErrorsInUI(false);
        private Setting m_Setting;

        private Unity.Mathematics.Random rando;


        private NativeArray<Entity> entities;


        private int runs = 0;
        private int runcycles = 256;
        private int extraCycles = 64;
        
        private float neededWealth = 0;

        private float carOwnershipRate = 0;
        private float targetOwnershipRate;  //TODO: make this a setting
        private float distanceToTargetRate = 0;

        private int qualifiedCims = 0;


        private int updateIndex = 0;
        private int updateRange; //TODO: Setting

        private bool extendedLogging; //TODO: Setting
        
        protected override void OnCreate()
        {
            base.OnCreate();
            log.Info(">>> " + nameof(OnCreate));
            //get all household entities
            querry = SystemAPI.QueryBuilder()
                .WithAll<Household>()
                .WithNone<Deleted>()
                .WithNone<HomelessHousehold>()
                .WithNone<CommuterHousehold>()
                .Build();

            rando = new Unity.Mathematics.Random();

            m_Setting = RealisticCarOwnershipMod.m_Setting;

            updateRange = m_Setting.Batchsize;


            targetOwnershipRate = m_Setting.TargetOwnershiprate;


            extendedLogging = m_Setting.EnableExtendedLogging;

            log.Info($"Settings: updateRange {updateRange} - targetOwnershipRate {targetOwnershipRate} - extendedLogging {extendedLogging}");
        }

        

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info(">>> "  + nameof(OnLoad));



        }

        public void OnDispose()
        {
            log.Info(nameof(OnDispose));
            if (m_Setting != null)
            {
                m_Setting.UnregisterInOptionsUI();
                m_Setting = null;
            }
        }

        /// <summary>
        ///     Calculates a needed salary to own cars based on the average salary of all entities
        /// </summary>
        /// <param name="entititites"></param>
        /// <returns></returns>
        private float CalculateNeededWealth(NativeArray<Entity> entititites )
        {
            float res = 0;
            float allsalary = 0;
            float mediansalary = 0;

            var entities = entititites;
            ComponentLookup<Household> householdsLookup = SystemAPI.GetComponentLookup<Household>(true);
            Household hh;

            int earners = 0; //number of peeps who actually got a job
            for (int i = 0; i < entities.Length; i++)
            {
                var hoho = entities[i];
                householdsLookup.TryGetComponent(hoho, out hh);

                if (hh.m_SalaryLastDay > 0)
                {
                    allsalary += hh.m_SalaryLastDay;
                    earners++;
                }

                if (i == (Math.Floor((double) (entities.Length / 2)))) 
                    { mediansalary = hh.m_SalaryLastDay; }
            }


            res = allsalary / earners;

            //pull more upwards in case the wealth distribution is shitty
            if (res < mediansalary) 
                { res = (mediansalary + res) / 2; }


            //adjust needed Wealth in order to better fullfill the target rate -> below rate => more cims qualify | above rate => less cims qualify
            float factor = carOwnershipRate / targetOwnershipRate;

            return res * 0.9f * factor;
        }


        /// <summary>
        /// Determins if the calculation should run
        /// realistically it doesnt need to run on every update so thats how I try to minimize impact
        /// 
        /// -1 -> no
        /// 1 -> yes
        /// 2 -> extraordinary cylce (more calculations)
        /// </summary>
        private int ShouldRun(int cycles, int extraordinary)
        {
            int res = -1;

            runs++;

            //prevent overflow
            if (runs > (int.MaxValue * 0.8))
                { runs = 0; }


            if ((runs % cycles) == 0)
                { res = 1; }

            if ((runs % extraordinary) == 0)
                { res = 2; }

            return res;
        }

        /// <summary>
        /// if a household is even allowed to buy a car
        /// 
        /// 
        /// 
        /// </summary>
        /// <param name="salary">last salary of houshold</param>
        /// <param name="adultNum">number of adults in hh</param>
        /// <returns>obama</returns>
        private bool QualifiesForCarOwnership(float salary, int adultNum, int carNum, GroupAmbienceType housingtype)
        {
            float neededwealthLocal = neededWealth;
            float faktor = 1;
            

            //maybe setting?
            if (housingtype.Equals(GroupAmbienceType.ResidentialLow))
                { faktor = 0.5f; }

            else if(housingtype.Equals(GroupAmbienceType.ResidentialMedium))
                { faktor = 0.95f; }

            else if (housingtype.Equals(GroupAmbienceType.ResidentialLowRent)) // since game simulation isnt that good at putting poor people in low rent; this is the way to reflect that poor cims own less cars
                { faktor = 1.5f; }

            else if (housingtype.Equals(GroupAmbienceType.ResidentialHigh)) 
                { faktor = 1.25f; }

            else if (housingtype.Equals(GroupAmbienceType.ResidentialMixed)) //higher than normal medium since mixed areas generally need less car ownership due to proximity to jobs/commercial
                { faktor = 1.1f; }

            else 
                { faktor = 1f; }

            // man if ONLY there was a way to make the process of comparing one value to a bunch of different ones easier. You could like *switch* between the cases...

            neededwealthLocal = neededWealth * faktor;

            //low chance to just buy a car regardless of stats - some people just own 20 cars for no reason I guess | max of 5 tho lol
            if (rando.NextFloat() > 0.0005f
                && salary > neededwealthLocal * 0.5
                && housingtype.Equals(GroupAmbienceType.ResidentialLow)
                && carNum < 5)
                    { return true; }

            if (salary > neededwealthLocal &&
                adultNum > carNum ) 
                    { return true;}

            return false;
        }



        // I cant figure out how the fuck I am supposed to get feedback/return from a job so everything now has to live here
        protected override void OnUpdate()
        {

            //calculation doesnt need to be done *this* often
            int spreadingFactor = (int) Math.Ceiling( (50 * Math.Pow(distanceToTargetRate, 2)) + 1 ); // a distance of 1 means targetrate = current rate => only do few cycles
                spreadingFactor = Math.Max(1,   spreadingFactor);
                spreadingFactor = Math.Min(extraCycles,  spreadingFactor);
            int shouldrun = ShouldRun(runcycles*spreadingFactor, runcycles*extraCycles);

            if (shouldrun < 0) 
                { return; }

            if (!entities.IsCreated) 
                { entities = querry.ToEntityArray(Allocator.Temp); }

            // prevents running in very small cities/cities with no cims at all
            if (entities.Length < 500)
            {
                if (shouldrun == 2)
                    { entities = querry.ToEntityArray(Allocator.Temp); }

                return;
            }

            // calculate needed wealth more often if its to smol
            if (neededWealth < 100) 
                { neededWealth = CalculateNeededWealth(entities); }


#region setup


            var tHousehold = SystemAPI.GetComponentTypeHandle<Household>(true);
            var tHNeeds = SystemAPI.GetComponentTypeHandle<HouseholdNeed>(true);

            try
            {

                // das big
                // much variables
                BufferLookup<OwnedVehicle> ownedVehicles = SystemAPI.GetBufferLookup<OwnedVehicle>(true);
                BufferLookup<HouseholdCitizen> citizens = SystemAPI.GetBufferLookup<HouseholdCitizen>(true);

                ComponentLookup<Deleted> deleteds = SystemAPI.GetComponentLookup<Deleted>(true);
                ComponentLookup<Temp> temps = SystemAPI.GetComponentLookup<Temp>(true);
                ComponentLookup<Game.Vehicles.PersonalCar> personalCars = SystemAPI.GetComponentLookup<Game.Vehicles.PersonalCar>(true);
                ComponentLookup<PropertyRenter> propertyRenters = SystemAPI.GetComponentLookup<PropertyRenter>(true);
                ComponentLookup<HouseholdNeed> householdneeds = SystemAPI.GetComponentLookup<HouseholdNeed>(true);
                ComponentLookup<Household> householdsLookup = SystemAPI.GetComponentLookup<Household>(true);
                ComponentLookup<Citizen> citizenLookup = SystemAPI.GetComponentLookup<Citizen>(true);
                ComponentLookup<PrefabRef> prefabLookup = SystemAPI.GetComponentLookup<PrefabRef>(true);
                ComponentLookup<GroupAmbienceData> housingTypeLookup = SystemAPI.GetComponentLookup<GroupAmbienceData>(true);


                int households = 0;
                int cars = 0;
                int[] householdCarSpread = { 0,0,0,0,0,0,0,0,0,0, 0, 0, 0 };
                int householdsWithNoCar = 0;

#endregion
#region calculation Run
                // calc for short - mostly used for debugging & stuff that doesnt need to be run every cycle
                // since we loop over every entity, it has to be smol
                if (shouldrun == 2)
                {
                    entities = querry.ToEntityArray(Allocator.Temp);

                    //updateRange = m_Setting.Batchsize;
                    //targetOwnershipRate = m_Setting.TargetOwnershiprate;
                    m_Setting = RealisticCarOwnershipMod.m_Setting;



                    updateRange = m_Setting.Batchsize;


                    targetOwnershipRate = m_Setting.TargetOwnershiprate;


                    extendedLogging = m_Setting.EnableExtendedLogging;

                    for (int i = 0; i < entities.Length; i++)
                    {
                        Entity entity = entities[i];
                        DynamicBuffer<OwnedVehicle> vehicles = ownedVehicles[entity];

                        if (!EntityManager.Exists(entity)) 
                            { continue; }

                        try
                            { propertyRenters.HasComponent(entity); } 
                        catch
                            { continue; }

                        if (!propertyRenters.TryGetComponent(entity, out PropertyRenter propertyRenter))
                            { continue; }

                        if (!ownedVehicles.HasBuffer(entity)) 
                            { householdsWithNoCar++; continue; }


                        if (vehicles.Length <  householdCarSpread.Length - 1)
                        {
                            householdCarSpread[vehicles.Length]++;
                        } else
                        {
                            householdCarSpread[householdCarSpread.Length-1]++;
                        }

                        households++;
                        if (vehicles.Length <= 100 && vehicles.Length >= 0)
                            { cars += vehicles.Length; }

                        else if (true)
                            { log.Info($"weird vehiclenum length for {entity.Index}: {vehicles.Length}"); }

                    }

                    carOwnershipRate = (float)(cars) / (float)(households);
                    distanceToTargetRate = carOwnershipRate / targetOwnershipRate;

                    if (extendedLogging)
                        { log.Info($"[{spreadingFactor}] {qualifiedCims} ({Math.Ceiling(neededWealth)}) |  {cars};{households};{householdsWithNoCar};[{string.Join(", ", householdCarSpread)}];{carOwnershipRate};{distanceToTargetRate}"); }

                    qualifiedCims = 0;
                    neededWealth = CalculateNeededWealth(entities);
                }

#endregion calculation Run
#region normal Run

                else if (shouldrun == 1)
                {

                    for (int i = 0; i < entities.Length && (i < updateRange); i++)
                    {
                        Entity entity = entities[i + updateIndex];

                        try
                            { if (!EntityManager.Exists(entity)) 
                                { continue; } }
                        catch 
                            { continue; }

                        try
                            { if (!EntityManager.HasComponent<PropertyRenter>(entity)) { continue; } }
                        catch
                            { continue; }

                        if (deleteds.HasComponent(entity)) { continue; }

                        if (!propertyRenters.TryGetComponent(entity, out PropertyRenter propertyRenter)) 
                            { continue; }

                        // since the base game already gives most households 1 car by default we dont need to look at those
                        if (!ownedVehicles.HasBuffer(entity)) 
                            { householdsWithNoCar++; continue; }

                        // if they already need smth then skip
                        householdneeds.TryGetComponent(entity, out HouseholdNeed need);
                        if (need.m_Resource != Resource.NoResource) 
                            { continue; }



                // get Number of Adults in the Family (no car owning kids :[ )

                        DynamicBuffer<HouseholdCitizen> householdMembers = citizens[entity];
                        int numberOfAdults = 0;


                        householdsLookup.TryGetComponent(entity, out Household household);


                        foreach (HouseholdCitizen member in householdMembers)
                        {
                            Entity memberEntity = member.m_Citizen;
                            citizenLookup.TryGetComponent(memberEntity, out Citizen cimInfo);
                            CitizenAge age = cimInfo.GetAge();

                            if (age.Equals(CitizenAge.Adult) ||
                                age.Equals(CitizenAge.Elderly))
                                { numberOfAdults++; }
                            else if (age.Equals(CitizenAge.Teen) && rando.NextFloat() < 0.25f) //teens have a 25% chance of counting as adult since they are also able to drive
                                { numberOfAdults++; }
                        }


                // get type of housing
                        GroupAmbienceType housingtype = GroupAmbienceType.None;

                        try
                        {
                            // path from household -> zonetype is way to long bro
                            propertyRenters.TryGetComponent(entity, out PropertyRenter livingAt);
                            prefabLookup.TryGetComponent(livingAt.m_Property, out PrefabRef prefab);
                            housingTypeLookup.TryGetComponent(prefab.m_Prefab, out GroupAmbienceData housingData);
                            housingtype = housingData.m_AmbienceType;
                        }
                        catch (Exception ex)
                            { log.Info($"could not find housingtype"); }


                // This part is the actual core of the mod
                        DynamicBuffer<OwnedVehicle> vehicles = ownedVehicles[entity];

                        if (QualifiesForCarOwnership(household.m_SalaryLastDay, numberOfAdults, vehicles.Length, housingtype))
                        {
                            if (need.m_Resource == Resource.NoResource)
                            {
                                need.m_Resource = Resource.Vehicles;
                                need.m_Amount = 50; //weight of car lol
                                                    // honestly kinda weird how the game keeps track of car-inventory in stores by weight
                                                    // as if a car dealership is only allowed to keep 8 tons of weight cars on their lot xd

                                SystemAPI.SetComponent(entity, need);

                                qualifiedCims++;
                            }
                        }
                    } //end loop (das big)
                }

#endregion Normal Run

            }
            finally
            {
                entities.Dispose();
            }


            updateIndex += updateRange;
            if (updateIndex > entities.Length)
                { updateIndex = 0; }
        }
    }
}
