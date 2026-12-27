# Product types

Every type has a fixed list of attributes, always in this order and always in the same
form and unit. So two laptops can be compared line by line, whoever made them. What is
not known stays empty.

Ask with the key of a type to get exactly its list; without a type, CretProduct finds
out which one it is. **Product types** in the menu shows the same lists, and
`GET /api/product-types` gives them to another system.

## Laptop

Key: `laptop`

| Attribute | Key | Form |
| --- | --- | --- |
| Processor | `processor` | Text |
| Processor cores | `processorCores` | Number |
| Memory | `memory` | Number, in GB |
| Memory type | `memoryType` | DDR3, DDR3L, LPDDR3, DDR4, LPDDR4, LPDDR4X, DDR5, LPDDR5, LPDDR5X |
| Storage | `storage` | Number, in GB |
| Storage type | `storageType` | SSD, NVMe SSD, SATA SSD, HDD, SSD and HDD, eMMC, UFS |
| Screen size | `screenSize` | Number, in inch |
| Resolution | `resolution` | Width x height, in pixels |
| Panel type | `panelType` | LCD, IPS, VA, TN, OLED, AMOLED |
| Brightness | `brightness` | Number, in nits |
| Refresh rate | `refreshRate` | Number, in Hz |
| Touchscreen | `touchscreen` | Yes or no |
| Graphics processor | `graphics` | Text |
| Wi-Fi | `wifi` | Wi-Fi 4, Wi-Fi 5, Wi-Fi 6, Wi-Fi 6E, Wi-Fi 7 |
| Bluetooth | `bluetooth` | 4.0, 4.1, 4.2, 5, 5.0, 5.1, 5.2, 5.3, 5.4, 6, 6.0, 6.1, 6.2 |
| USB-A ports | `usbAPorts` | Number |
| USB-C ports | `usbCPorts` | Number |
| Thunderbolt ports | `thunderboltPorts` | Number |
| HDMI ports | `hdmiPorts` | Number |
| HDMI version | `hdmiVersion` | 1.4, 2.0, 2.1, 2.2 |
| Video over USB-C | `usbCVideo` | Yes or no |
| Ethernet ports | `ethernetPorts` | Number |
| Audio jack | `audioJack` | Yes or no |
| Card reader | `cardReader` | None, SD, microSD |
| Keyboard layout | `keyboardLayout` | AZERTY, QWERTY, QWERTZ |
| Keyboard language | `keyboardLanguage` | Belgian, French, Dutch, German, Swiss, UK English, Irish, US English, US International, Spanish, Italian, Portuguese, Danish, Norwegian, Swedish and Finnish, Nordic, Icelandic, Polish, Czech, Slovak, Hungarian, Romanian, Bulgarian, Slovenian, Croatian, Estonian, Latvian, Lithuanian, Greek, Turkish, Ukrainian, Hebrew, Arabic, Canadian French, Latin American Spanish, Brazilian Portuguese, Japanese, Korean |
| Numeric keypad | `numericKeypad` | Yes or no |
| Battery energy | `batteryEnergy` | Number, in Wh |
| Webcam | `webcam` | Number, in MP |
| Weight | `weight` | Number, in kg |
| Operating system | `operatingSystem` | Windows 11, Windows 11 Home, Windows 11 Home in S mode, Windows 11 Pro, Windows 11 Pro Education, Windows 10, Windows 10 Home, Windows 10 Pro, macOS, ChromeOS, Linux, FreeDOS, No operating system, Android, iOS, iPadOS |
| Warranty | `warranty` | Number, in months |
| Colour | `color` | Text |

## Smartphone

Key: `smartphone`

| Attribute | Key | Form |
| --- | --- | --- |
| Processor | `processor` | Text |
| Memory | `memory` | Number, in GB |
| Storage | `storage` | Number, in GB |
| Memory card slot | `memoryCardSlot` | Yes or no |
| Screen size | `screenSize` | Number, in inch |
| Resolution | `resolution` | Width x height, in pixels |
| Panel type | `panelType` | LCD, IPS, VA, TN, OLED, AMOLED |
| Refresh rate | `refreshRate` | Number, in Hz |
| Peak brightness | `peakBrightness` | Number, in nits |
| Main camera | `mainCamera` | Number, in MP |
| Ultra-wide camera | `ultraWideCamera` | Number, in MP |
| Telephoto camera | `telephotoCamera` | Number, in MP |
| Front camera | `frontCamera` | Number, in MP |
| Mobile network | `mobileNetwork` | None, 3G, 4G, 5G |
| SIM | `sim` | SIM, Two SIMs, SIM and eSIM, Two SIMs and eSIM, Only eSIM |
| Wi-Fi | `wifi` | Wi-Fi 4, Wi-Fi 5, Wi-Fi 6, Wi-Fi 6E, Wi-Fi 7 |
| Bluetooth | `bluetooth` | 4.0, 4.1, 4.2, 5, 5.0, 5.1, 5.2, 5.3, 5.4, 6, 6.0, 6.1, 6.2 |
| NFC | `nfc` | Yes or no |
| Charging connector | `usbConnector` | USB-C, Lightning, Micro-USB |
| Audio jack | `audioJack` | Yes or no |
| Battery capacity | `batteryCapacity` | Number, in mAh |
| Charging power | `chargingPower` | Number, in W |
| Wireless charging | `wirelessCharging` | Yes or no |
| Water resistance | `waterResistance` | None, IP52, IP53, IP54, IP55, IP57, IP58, IP64, IP65, IP66, IP67, IP68, IP69, IP69K |
| Weight | `weight` | Number, in kg |
| Operating system | `operatingSystem` | Windows 11, Windows 11 Home, Windows 11 Home in S mode, Windows 11 Pro, Windows 11 Pro Education, Windows 10, Windows 10 Home, Windows 10 Pro, macOS, ChromeOS, Linux, FreeDOS, No operating system, Android, iOS, iPadOS |
| Warranty | `warranty` | Number, in months |
| Colour | `color` | Text |

## Tablet

Key: `tablet`

| Attribute | Key | Form |
| --- | --- | --- |
| Processor | `processor` | Text |
| Processor cores | `processorCores` | Number |
| Memory | `memory` | Number, in GB |
| Storage | `storage` | Number, in GB |
| Screen size | `screenSize` | Number, in inch |
| Resolution | `resolution` | Width x height, in pixels |
| Panel type | `panelType` | LCD, IPS, VA, TN, OLED, AMOLED |
| Brightness | `brightness` | Number, in nits |
| Refresh rate | `refreshRate` | Number, in Hz |
| Main camera | `mainCamera` | Number, in MP |
| Front camera | `frontCamera` | Number, in MP |
| Mobile network | `mobileNetwork` | None, 3G, 4G, 5G |
| Wi-Fi | `wifi` | Wi-Fi 4, Wi-Fi 5, Wi-Fi 6, Wi-Fi 6E, Wi-Fi 7 |
| Bluetooth | `bluetooth` | 4.0, 4.1, 4.2, 5, 5.0, 5.1, 5.2, 5.3, 5.4, 6, 6.0, 6.1, 6.2 |
| Charging connector | `usbConnector` | USB-C, Lightning, Micro-USB |
| Audio jack | `audioJack` | Yes or no |
| Battery energy | `batteryEnergy` | Number, in Wh |
| Battery capacity | `batteryCapacity` | Number, in mAh |
| Pen support | `penSupport` | Yes or no |
| Weight | `weight` | Number, in kg |
| Operating system | `operatingSystem` | Windows 11, Windows 11 Home, Windows 11 Home in S mode, Windows 11 Pro, Windows 11 Pro Education, Windows 10, Windows 10 Home, Windows 10 Pro, macOS, ChromeOS, Linux, FreeDOS, No operating system, Android, iOS, iPadOS |
| Warranty | `warranty` | Number, in months |
| Colour | `color` | Text |

## Monitor

Key: `monitor`

| Attribute | Key | Form |
| --- | --- | --- |
| Screen size | `screenSize` | Number, in inch |
| Resolution | `resolution` | Width x height, in pixels |
| Aspect ratio | `aspectRatio` | 16:9, 16:10, 21:9, 32:9, 3:2, 4:3, 5:4, 1:1 |
| Panel type | `panelType` | LCD, IPS, VA, TN, OLED, AMOLED |
| Brightness | `brightness` | Number, in nits |
| Contrast (to 1) | `contrast` | Number |
| Refresh rate | `refreshRate` | Number, in Hz |
| Response time | `responseTime` | Number, in ms |
| Curved | `curved` | Yes or no |
| HDMI ports | `hdmiPorts` | Number |
| DisplayPort inputs | `displayPorts` | Number |
| USB-C ports | `usbCPorts` | Number |
| Power over USB-C | `usbCPower` | Number, in W |
| USB-A ports | `usbAPorts` | Number |
| Ethernet ports | `ethernetPorts` | Number |
| Speakers | `speakers` | Yes or no |
| Height adjustment | `heightAdjustment` | Yes or no |
| Rotates to portrait | `pivot` | Yes or no |
| VESA mount | `vesaMount` | None, 75 x 75, 100 x 100, 200 x 100, 200 x 200 |
| Energy class | `energyClass` | A, B, C, D, E, F, G |
| Weight | `weight` | Number, in kg |
| Warranty | `warranty` | Number, in months |
| Colour | `color` | Text |

## Printer

Key: `printer`

| Attribute | Key | Form |
| --- | --- | --- |
| Technology | `printTechnology` | Laser, LED, Inkjet, Ink tank, Thermal, Dot matrix |
| Prints in colour | `colorPrinting` | Yes or no |
| Speed in black | `printSpeedMono` | Number, in ppm |
| Speed in colour | `printSpeedColor` | Number, in ppm |
| Print resolution | `printResolution` | Width x height, in dpi |
| Scans | `scanner` | Yes or no |
| Faxes | `fax` | Yes or no |
| Largest paper | `paperSize` | A6, A5, A4, A3, A3+, A2, A1, A0, Labels |
| Prints on both sides | `duplexPrinting` | Yes or no |
| Document feeder | `documentFeeder` | Yes or no |
| Paper capacity | `paperCapacity` | Number, in sheets |
| Wireless network | `wirelessNetwork` | Yes or no |
| Ethernet ports | `ethernetPorts` | Number |
| Prints from a phone | `mobilePrinting` | Yes or no |
| Width | `width` | Number, in mm |
| Height | `height` | Number, in mm |
| Depth | `depth` | Number, in mm |
| Weight | `weight` | Number, in kg |
| Warranty | `warranty` | Number, in months |
| Colour | `color` | Text |

## Video game

Key: `game`

| Attribute | Key | Form |
| --- | --- | --- |
| Platform | `platform` | PlayStation, PlayStation 2, PlayStation 3, PlayStation 4, PlayStation 5, PSP, PS Vita, Xbox, Xbox 360, Xbox One, Xbox Series X\|S, Nintendo Switch, Nintendo Switch 2, Wii, Wii U, GameCube, Nintendo 64, SNES, NES, Game Boy, Game Boy Color, Game Boy Advance, Nintendo DS, Nintendo 3DS, Master System, Mega Drive, Game Gear, Saturn, Dreamcast, PC |
| Region | `region` | PAL, NTSC-U, NTSC-J |
| Edition | `edition` | Text |
| Box language | `boxLanguage` | Several languages, English, German, French, Spanish, Italian, Dutch, Portuguese, Nordic, Polish, Russian, Japanese |
| Age rating | `ageRating` | PEGI 3, PEGI 7, PEGI 12, PEGI 16, PEGI 18, USK 0, USK 6, USK 12, USK 16, USK 18, ELSPA 3+, ELSPA 11+, ELSPA 15+, ELSPA 18+, ESRB E, ESRB E10+, ESRB T, ESRB M, CERO A, CERO B, CERO C, CERO D, CERO Z |
| Genre | `genre` | Action, Fighting, Platform, Shooter, Stealth, Adventure, Action-adventure, Horror, Music, Party, Puzzle, Racing, Role-playing, Simulation, Sports, Strategy |
| Developer | `developer` | Text |
| Publisher | `publisher` | Text |
| Release date | `releaseDate` | Date |

## Other

Key: `general`

| Attribute | Key | Form |
| --- | --- | --- |
| Connection | `connection` | Wired, Wireless, Wired and wireless, None |
| Power source | `powerSource` | Mains, Built-in battery, Replaceable batteries, USB, Network cable (PoE), None |
| Width | `width` | Number, in mm |
| Height | `height` | Number, in mm |
| Depth | `depth` | Number, in mm |
| Weight | `weight` | Number, in kg |
| Colour | `color` | Text |
| Warranty | `warranty` | Number, in months |
