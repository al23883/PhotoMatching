// Clubs across Europe's top leagues and major divisions, for the shirt form's club picker.
// The picker also allows free text, so a club missing here can still be typed.
const raw = [
  // England — Premier League
  'Arsenal', 'Aston Villa', 'Bournemouth', 'Brentford', 'Brighton & Hove Albion', 'Burnley',
  'Chelsea', 'Crystal Palace', 'Everton', 'Fulham', 'Ipswich Town', 'Leeds United', 'Leicester City',
  'Liverpool', 'Luton Town', 'Manchester City', 'Manchester United', 'Newcastle United',
  'Nottingham Forest', 'Sheffield United', 'Southampton', 'Sunderland', 'Tottenham Hotspur',
  'West Ham United', 'Wolverhampton Wanderers',
  // England — Championship & notable EFL
  'Birmingham City', 'Blackburn Rovers', 'Bolton Wanderers', 'Bristol City', 'Cardiff City',
  'Charlton Athletic', 'Coventry City', 'Derby County', 'Huddersfield Town', 'Hull City',
  'Middlesbrough', 'Millwall', 'Norwich City', 'Oxford United', 'Plymouth Argyle', 'Portsmouth',
  'Preston North End', 'Queens Park Rangers', 'Reading', 'Rotherham United', 'Sheffield Wednesday',
  'Stoke City', 'Swansea City', 'Watford', 'West Bromwich Albion', 'Wrexham',
  // Spain — La Liga & recent
  'Deportivo Alavés', 'Almería', 'Athletic Club', 'Atlético Madrid', 'Barcelona', 'Real Betis',
  'Cádiz', 'Celta Vigo', 'Elche', 'Espanyol', 'Getafe', 'Girona', 'Granada', 'Las Palmas',
  'Leganés', 'Levante', 'Mallorca', 'Osasuna', 'Rayo Vallecano', 'Real Madrid', 'Real Sociedad',
  'Real Valladolid', 'Sevilla', 'Valencia', 'Villarreal',
  // Italy — Serie A & recent
  'Atalanta', 'Bologna', 'Cagliari', 'Como', 'Cremonese', 'Empoli', 'Fiorentina', 'Frosinone',
  'Genoa', 'Hellas Verona', 'Inter Milan', 'Juventus', 'Lazio', 'Lecce', 'AC Milan', 'Monza',
  'Napoli', 'Parma', 'Pisa', 'Roma', 'Salernitana', 'Sassuolo', 'Torino', 'Udinese', 'Venezia',
  // Germany — Bundesliga & recent
  'FC Augsburg', 'Bayer Leverkusen', 'Bayern Munich', 'VfL Bochum', 'Borussia Dortmund',
  'Borussia Mönchengladbach', 'Eintracht Frankfurt', 'SC Freiburg', 'Hamburger SV',
  '1. FC Heidenheim', 'Hertha BSC', 'Hoffenheim', 'Holstein Kiel', '1. FC Köln', 'RB Leipzig',
  'Mainz 05', 'St. Pauli', 'Schalke 04', 'Union Berlin', 'VfB Stuttgart', 'Werder Bremen',
  'VfL Wolfsburg',
  // France — Ligue 1 & notable Ligue 2
  'Angers', 'Auxerre', 'Bordeaux', 'Brest', 'Le Havre', 'Lens', 'Lille', 'Lorient', 'Lyon',
  'Marseille', 'Metz', 'Monaco', 'Montpellier', 'Nantes', 'Nice', 'Paris FC', 'Paris Saint-Germain',
  'Reims', 'Rennes', 'Saint-Étienne', 'Strasbourg', 'Toulouse',
  // Netherlands — Eredivisie
  'Ajax', 'AZ Alkmaar', 'Feyenoord', 'Fortuna Sittard', 'Go Ahead Eagles', 'Groningen',
  'Heracles Almelo', 'NEC Nijmegen', 'PEC Zwolle', 'PSV Eindhoven', 'SC Heerenveen',
  'Sparta Rotterdam', 'FC Twente', 'FC Utrecht', 'Vitesse', 'Willem II',
  // Portugal — Primeira Liga
  'Arouca', 'Benfica', 'Boavista', 'SC Braga', 'Casa Pia', 'Estoril', 'Famalicão', 'Farense',
  'Gil Vicente', 'Moreirense', 'Nacional', 'FC Porto', 'Rio Ave', 'Santa Clara', 'Sporting CP',
  'Vitória de Guimarães',
  // Scotland — Premiership
  'Aberdeen', 'Celtic', 'Dundee', 'Dundee United', 'Falkirk', 'Heart of Midlothian', 'Hibernian',
  'Kilmarnock', 'Livingston', 'Motherwell', 'Rangers', 'Ross County', 'St Johnstone', 'St Mirren',
  // Belgium — Pro League
  'Anderlecht', 'Royal Antwerp', 'Cercle Brugge', 'Charleroi', 'Club Brugge', 'KAA Gent', 'Genk',
  'KV Mechelen', 'OH Leuven', 'Sint-Truiden', 'Standard Liège', 'Union Saint-Gilloise', 'Westerlo',
  // Turkey — Süper Lig
  'Adana Demirspor', 'Alanyaspor', 'Antalyaspor', 'Başakşehir', 'Beşiktaş', 'Fenerbahçe',
  'Galatasaray', 'Gaziantep FK', 'Kasımpaşa', 'Konyaspor', 'Çaykur Rizespor', 'Samsunspor',
  'Sivasspor', 'Trabzonspor',
  // Greece — Super League
  'AEK Athens', 'Aris', 'Atromitos', 'OFI Crete', 'Olympiacos', 'Panathinaikos', 'PAOK', 'Volos',
  // Austria — Bundesliga
  'Austria Vienna', 'LASK', 'Rapid Vienna', 'Red Bull Salzburg', 'Sturm Graz', 'Wolfsberger AC',
  // Switzerland — Super League
  'FC Basel', 'Grasshopper Club Zürich', 'FC Lugano', 'FC Luzern', 'Servette', 'FC St. Gallen',
  'Young Boys', 'FC Zürich',
  // Russia & Ukraine
  'CSKA Moscow', 'Dynamo Moscow', 'Krasnodar', 'Lokomotiv Moscow', 'Spartak Moscow',
  'Zenit Saint Petersburg', 'Dynamo Kyiv', 'Shakhtar Donetsk',
  // Rest of Europe — major clubs
  'Dinamo Zagreb', 'Hajduk Split', 'Red Star Belgrade', 'Partizan', 'Slavia Prague', 'Sparta Prague',
  'Viktoria Plzeň', 'Legia Warsaw', 'Lech Poznań', 'FC Copenhagen', 'Midtjylland', 'Brøndby',
  'Bodø/Glimt', 'Molde', 'Rosenborg', 'Malmö FF', 'AIK', 'Djurgården', 'Ludogorets', 'Olympiacos Nicosia',
  'APOEL', 'Maccabi Tel Aviv', 'Ferencváros', 'Dinamo Minsk',
]

export const clubs = [...new Set(raw)].sort((a, b) => a.localeCompare(b))

// Primary + secondary kit colours per club, for the swatch shown next to each team.
// Clubs not listed fall back to a neutral slate swatch via colorsFor().
export const clubColors = {
  // England
  'Arsenal': ['#EF0107', '#FFFFFF'], 'Aston Villa': ['#95BFE5', '#670E36'], 'Bournemouth': ['#DA291C', '#000000'],
  'Brentford': ['#E30613', '#FFFFFF'], 'Brighton & Hove Albion': ['#0057B8', '#FFFFFF'], 'Burnley': ['#6C1D45', '#99D6EA'],
  'Chelsea': ['#034694', '#FFFFFF'], 'Crystal Palace': ['#1B458F', '#C4122E'], 'Everton': ['#003399', '#FFFFFF'],
  'Fulham': ['#FFFFFF', '#000000'], 'Ipswich Town': ['#0044A9', '#FFFFFF'], 'Leeds United': ['#FFFFFF', '#1D428A'],
  'Leicester City': ['#003090', '#FDBE11'], 'Liverpool': ['#C8102E', '#00B2A9'], 'Luton Town': ['#F78F1E', '#002D62'],
  'Manchester City': ['#6CABDD', '#1C2C5B'], 'Manchester United': ['#DA291C', '#FBE122'], 'Newcastle United': ['#241F20', '#FFFFFF'],
  'Nottingham Forest': ['#DD0000', '#FFFFFF'], 'Sheffield United': ['#EE2737', '#FFFFFF'], 'Southampton': ['#D71920', '#FFFFFF'],
  'Sunderland': ['#EB172B', '#FFFFFF'], 'Tottenham Hotspur': ['#FFFFFF', '#132257'], 'West Ham United': ['#7A263A', '#1BB1E7'],
  'Wolverhampton Wanderers': ['#FDB913', '#231F20'], 'Birmingham City': ['#0000FF', '#FFFFFF'], 'Blackburn Rovers': ['#009EE0', '#FFFFFF'],
  'Bolton Wanderers': ['#FFFFFF', '#263B80'], 'Bristol City': ['#E21C38', '#FFFFFF'], 'Cardiff City': ['#0070B5', '#FFFFFF'],
  'Charlton Athletic': ['#E8112D', '#FFFFFF'], 'Coventry City': ['#6CB4EE', '#000000'], 'Derby County': ['#FFFFFF', '#000000'],
  'Huddersfield Town': ['#0073CF', '#FFFFFF'], 'Hull City': ['#F18A01', '#000000'], 'Middlesbrough': ['#E21C38', '#FFFFFF'],
  'Millwall': ['#001D5E', '#FFFFFF'], 'Norwich City': ['#00A650', '#FFF200'], 'Oxford United': ['#FFD700', '#001E62'],
  'Plymouth Argyle': ['#007B5F', '#FFFFFF'], 'Portsmouth': ['#001489', '#FFFFFF'], 'Preston North End': ['#FFFFFF', '#B2945A'],
  'Queens Park Rangers': ['#1D5BA4', '#FFFFFF'], 'Reading': ['#004494', '#FFFFFF'], 'Rotherham United': ['#DD1E3E', '#FFFFFF'],
  'Sheffield Wednesday': ['#0066B3', '#FFFFFF'], 'Stoke City': ['#E03A3E', '#FFFFFF'], 'Swansea City': ['#FFFFFF', '#000000'],
  'Watford': ['#FBEE23', '#ED2127'], 'West Bromwich Albion': ['#122F67', '#FFFFFF'], 'Wrexham': ['#E2231A', '#FFFFFF'],
  // Spain
  'Deportivo Alavés': ['#0761AF', '#FFFFFF'], 'Almería': ['#CB0B2A', '#FFFFFF'], 'Athletic Club': ['#EE2523', '#FFFFFF'],
  'Atlético Madrid': ['#CB3524', '#FFFFFF'], 'Barcelona': ['#A50044', '#004D98'], 'Real Betis': ['#00954C', '#FFFFFF'],
  'Cádiz': ['#FEE000', '#0045A5'], 'Celta Vigo': ['#8AC3EE', '#FFFFFF'], 'Elche': ['#00623A', '#FFFFFF'],
  'Espanyol': ['#0067B1', '#FFFFFF'], 'Getafe': ['#005999', '#FFFFFF'], 'Girona': ['#CD2534', '#FFFFFF'],
  'Granada': ['#C40B2E', '#FFFFFF'], 'Las Palmas': ['#FEDD00', '#004F9F'], 'Leganés': ['#005BAC', '#FFFFFF'],
  'Levante': ['#004F9E', '#B4053C'], 'Mallorca': ['#E20613', '#000000'], 'Osasuna': ['#0A346F', '#D2122E'],
  'Rayo Vallecano': ['#FFFFFF', '#E53027'], 'Real Madrid': ['#FFFFFF', '#FEBE10'], 'Real Sociedad': ['#0067B1', '#FFFFFF'],
  'Real Valladolid': ['#921A80', '#FFFFFF'], 'Sevilla': ['#FFFFFF', '#D81E05'], 'Valencia': ['#FFFFFF', '#000000'],
  'Villarreal': ['#FFE667', '#005187'],
  // Italy
  'Atalanta': ['#1D1D1B', '#2E5FA3'], 'Bologna': ['#1A2F48', '#A21C28'], 'Cagliari': ['#9E1B32', '#0C2340'],
  'Como': ['#005CA9', '#FFFFFF'], 'Cremonese': ['#AF2330', '#4B4B4B'], 'Empoli': ['#00579C', '#FFFFFF'],
  'Fiorentina': ['#592C82', '#FFFFFF'], 'Genoa': ['#9B2F3A', '#1E3A5F'], 'Hellas Verona': ['#FFE400', '#0A2342'],
  'Inter Milan': ['#010E80', '#000000'], 'Juventus': ['#000000', '#FFFFFF'], 'Lazio': ['#87D8F7', '#FFFFFF'],
  'Lecce': ['#E30613', '#F9D616'], 'AC Milan': ['#FB090B', '#000000'], 'Monza': ['#E30613', '#FFFFFF'],
  'Napoli': ['#12A0D7', '#FFFFFF'], 'Parma': ['#FFD700', '#004C9F'], 'Roma': ['#8E1F2F', '#F0BC42'],
  'Torino': ['#881B1F', '#FFFFFF'], 'Udinese': ['#000000', '#FFFFFF'], 'Venezia': ['#000000', '#F7A600'],
  // Germany
  'FC Augsburg': ['#BA3733', '#46714D'], 'Bayer Leverkusen': ['#E32219', '#000000'], 'Bayern Munich': ['#DC052D', '#FFFFFF'],
  'VfL Bochum': ['#005CA9', '#FFFFFF'], 'Borussia Dortmund': ['#FDE100', '#000000'], 'Borussia Mönchengladbach': ['#FFFFFF', '#000000'],
  'Eintracht Frankfurt': ['#000000', '#E1000F'], 'SC Freiburg': ['#000000', '#E2001A'], 'Hamburger SV': ['#003DA5', '#FFFFFF'],
  '1. FC Heidenheim': ['#E30613', '#003DA5'], 'Hertha BSC': ['#004F9F', '#FFFFFF'], 'Hoffenheim': ['#1C63B7', '#FFFFFF'],
  'Holstein Kiel': ['#004B9E', '#D71920'], '1. FC Köln': ['#FFFFFF', '#ED1C24'], 'RB Leipzig': ['#DD0741', '#001F47'],
  'Mainz 05': ['#C3141E', '#FFFFFF'], 'St. Pauli': ['#61351E', '#FFFFFF'], 'Schalke 04': ['#004D9D', '#FFFFFF'],
  'Union Berlin': ['#EB1923', '#FFE500'], 'VfB Stuttgart': ['#FFFFFF', '#E32219'], 'Werder Bremen': ['#1D9053', '#FFFFFF'],
  'VfL Wolfsburg': ['#65B32E', '#FFFFFF'],
  // France
  'Angers': ['#000000', '#FFFFFF'], 'Auxerre': ['#0055A4', '#FFFFFF'], 'Bordeaux': ['#00209F', '#A50E2D'],
  'Brest': ['#E2001A', '#FFFFFF'], 'Le Havre': ['#0D4FA0', '#87CEEB'], 'Lens': ['#FFED00', '#E2001A'],
  'Lille': ['#E01E13', '#FFFFFF'], 'Lorient': ['#F57D20', '#000000'], 'Lyon': ['#FFFFFF', '#0A2342'],
  'Marseille': ['#2FAEE0', '#FFFFFF'], 'Metz': ['#7B0828', '#FFFFFF'], 'Monaco': ['#E51B22', '#FFFFFF'],
  'Montpellier': ['#0A2342', '#F47C20'], 'Nantes': ['#FCD116', '#008D36'], 'Nice': ['#000000', '#E2001A'],
  'Paris FC': ['#004996', '#FFFFFF'], 'Paris Saint-Germain': ['#004170', '#DA291C'], 'Reims': ['#E2001A', '#FFFFFF'],
  'Rennes': ['#E23024', '#000000'], 'Saint-Étienne': ['#009A44', '#FFFFFF'], 'Strasbourg': ['#0075BF', '#FFFFFF'],
  'Toulouse': ['#5F259F', '#FFFFFF'],
  // Rest of Europe
  'Ajax': ['#D2122E', '#FFFFFF'], 'PSV Eindhoven': ['#ED1C24', '#FFFFFF'], 'Feyenoord': ['#E30613', '#FFFFFF'],
  'Benfica': ['#E30613', '#FFFFFF'], 'FC Porto': ['#00428C', '#FFFFFF'], 'Sporting CP': ['#008057', '#FFFFFF'],
  'SC Braga': ['#E30613', '#FFFFFF'], 'Celtic': ['#018749', '#FFFFFF'], 'Rangers': ['#1B458F', '#FFFFFF'],
  'Heart of Midlothian': ['#86232C', '#FFFFFF'], 'Hibernian': ['#00843D', '#FFFFFF'], 'Aberdeen': ['#E03A3E', '#FFFFFF'],
  'Anderlecht': ['#5B2D8E', '#FFFFFF'], 'Club Brugge': ['#005CA9', '#000000'], 'Genk': ['#0A3D8F', '#FFFFFF'],
  'KAA Gent': ['#0068B4', '#FFFFFF'], 'Standard Liège': ['#E30613', '#FFFFFF'], 'Galatasaray': ['#A90432', '#FDB912'],
  'Fenerbahçe': ['#0A1C4E', '#FFED00'], 'Beşiktaş': ['#000000', '#FFFFFF'], 'Trabzonspor': ['#7B1E3A', '#87CEEB'],
  'Olympiacos': ['#E30613', '#FFFFFF'], 'Panathinaikos': ['#00693E', '#FFFFFF'], 'AEK Athens': ['#FFE600', '#000000'],
  'PAOK': ['#000000', '#FFFFFF'], 'Red Bull Salzburg': ['#E2001A', '#FFFFFF'], 'Rapid Vienna': ['#009640', '#FFFFFF'],
  'Sturm Graz': ['#000000', '#FFFFFF'], 'FC Basel': ['#E2001A', '#0A4EA2'], 'Young Boys': ['#FFE500', '#000000'],
  'Zenit Saint Petersburg': ['#0A3B7C', '#87CEEB'], 'Spartak Moscow': ['#E2001A', '#FFFFFF'], 'CSKA Moscow': ['#A0122E', '#0A3B7C'],
  'Shakhtar Donetsk': ['#F7941E', '#000000'], 'Dynamo Kyiv': ['#0A4EA2', '#FFFFFF'], 'Dinamo Zagreb': ['#0A54A6', '#FFFFFF'],
  'Hajduk Split': ['#FFFFFF', '#0A54A6'], 'Red Star Belgrade': ['#E2001A', '#FFFFFF'], 'Partizan': ['#000000', '#FFFFFF'],
  'Slavia Prague': ['#D7152A', '#FFFFFF'], 'Sparta Prague': ['#8B1B2F', '#FFFFFF'], 'Legia Warsaw': ['#024731', '#FFFFFF'],
  'FC Copenhagen': ['#122A6B', '#FFFFFF'], 'Malmö FF': ['#0068B4', '#FFFFFF'], 'Bodø/Glimt': ['#FFE000', '#000000'],
  'Rosenborg': ['#FFFFFF', '#000000'], 'Ferencváros': ['#167A3C', '#FFFFFF'],
}

const FALLBACK_COLORS = ['#8A929B', '#D7DCE1']
export const colorsFor = (club) => clubColors[club] || FALLBACK_COLORS
