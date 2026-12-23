using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Ties each container of a house search to what stands in the start house, and plays its opening. Without
    /// furniture models the boxes stay as they are and nothing is shown.
    /// </summary>
    public sealed class SearchViews
    {
        private const float PackHeightMetres = 0.3f;
        private const float ForeverSeconds = float.PositiveInfinity;

        private readonly StartHouse _house;
        private readonly FurnitureModels _models;
        private readonly StartHouseSettings _settings;
        private readonly StartHouseLook _look;
        private RoomPropModels _roomProps = new RoomPropModels();
        private readonly Dictionary<SearchContainer, SearchView> _views = new Dictionary<SearchContainer, SearchView>();

        public SearchViews(StartHouse house, FurnitureModels models, StartHouseSettings settings, StartHouseLook look)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        /// <summary>Shows loose finds as these models: planks as planks, the rest as a toolbox.</summary>
        public SearchViews WithFinds(RoomPropModels roomProps)
        {
            _roomProps = roomProps ?? throw new ArgumentNullException(nameof(roomProps));
            return this;
        }

        public SearchViews Watch(HouseSearch search)
        {
            foreach (RoomSearch room in (search ?? throw new ArgumentNullException(nameof(search))).Rooms)
            {
                foreach (SearchContainer item in room.Containers)
                {
                    Add(item);
                }
            }

            search.ContainerOpened += OnContainerOpened;
            return this;
        }

        /// <summary>The model a container is shown with; false when it has none.</summary>
        public bool TryGetModel(SearchContainer item, out GameObject model)
        {
            bool hasView = _views.TryGetValue(item, out SearchView view);
            model = hasView ? view.gameObject : null;
            return hasView;
        }

        /// <summary>Opens everything to look at, with loot that stays; for photo tours. The search itself is untouched.</summary>
        public void ShowAllOpen()
        {
            var motion = new OpeningMotion(0f, _settings.OpenSeconds, ForeverSeconds);
            foreach (KeyValuePair<SearchContainer, SearchView> view in _views)
            {
                bool isCupboard = view.Key.IsCupboard;
                view.Value.Open(new Findings(!isCupboard, !isCupboard, isCupboard), OpeningKind.Cupboard, motion);
            }
        }

        private void Add(SearchContainer item)
        {
            if (item.IsPack)
            {
                AddPack(item);
                return;
            }

            if (_house.Parts.TryGetFurniture(item.Piece, out FurnitureRig rig))
            {
                float height = item.IsCupboard ? _look.TallFurnitureMetres : _look.LowFurnitureMetres;
                AddView(item, rig.gameObject, new LootDisplay(_models, rig.transform, rig, height));
            }
        }

        private void AddPack(SearchContainer item)
        {
            GameObject find = item.IsWoodPile ? _roomProps.LoosePlanks : _roomProps.Toolbox;
            GameObject model = find != null ? find : _models.Pack;
            if (model == null)
            {
                return;
            }

            GameObject pack = UnityEngine.Object.Instantiate(model, item.Centre.ToUnity(), Quaternion.identity, _house.Parts.Root);
            _house.Parts.Add(_house.Frame.FloorOf(item.Centre.ToUnity()), pack);
            AddView(item, pack, new LootDisplay(_models, pack.transform, null, PackHeightMetres));
        }

        private void AddView(SearchContainer item, GameObject owner, LootDisplay loot)
        {
            SearchView view = owner.AddComponent<SearchView>();
            view.Construct(owner.GetComponent<FurnitureRig>(), loot);
            view.ShowClosed(item.IsLocked);
            _views.Add(item, view);
        }

        private void OnContainerOpened(SearchContainer item, OpeningKind opening)
        {
            if (!_views.TryGetValue(item, out SearchView view))
            {
                return;
            }

            float partsStartSeconds = new OpeningTiming(_settings).PartsStartSeconds(opening);
            var motion = new OpeningMotion(partsStartSeconds, _settings.OpenSeconds, _settings.LootShowSeconds);
            view.Open(new Findings(item.MoneyFound > 0, item.FoundKey, item.FoundRifle), opening, motion);
        }
    }
}
