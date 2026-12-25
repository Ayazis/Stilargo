"""The built (not scanned, not alive) models of the Rooftops package."""
from remains_rooftops_growth import crow_nest, pigeons_row, roof_sapling
from remains_rooftops_roof import aerial_bent, aerial_fallen, chimney_cowl_rusted, siren_rusted, weathervane_bent
from remains_rooftops_street import (advertising_column, bus_shelter_frame, bus_stop_post, street_clock_stopped,
                                     street_drain_sunk)

BUILT = {
    "PigeonsRow": pigeons_row,
    "CrowNest": crow_nest,
    "RoofSapling": roof_sapling,
    "BusShelterFrame": bus_shelter_frame,
    "StreetClockStopped": street_clock_stopped,
    "BusStopPost": bus_stop_post,
    "AdvertisingColumn": advertising_column,
    "StreetDrainSunk": street_drain_sunk,
    "AerialBent": aerial_bent,
    "AerialFallen": aerial_fallen,
    "WeathervaneBent": weathervane_bent,
    "SirenRusted": siren_rusted,
    "ChimneyCowlRusted": chimney_cowl_rusted,
}
