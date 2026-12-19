using UnityEngine;

namespace MacacosNoEspaco.SpaceCenter
{
    /// Prédio clicável do Centro Espacial. facilityId é o que o FacilityMenuController entende:
    /// hangar, mission, research, tracking, astronauts (race ainda não tem tela própria).
    public sealed class Building : MonoBehaviour
    {
        public string facilityId;
        public string displayName;

        /// Atualizado pelo SpaceCenterInput quando o mouse está sobre o prédio.
        public bool Hovered { get; set; }
    }
}
