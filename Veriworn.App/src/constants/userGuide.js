// The help guide at /help, open to everyone: its chapters, and for each screen the screenshot, the points to look at and a tip.
// `at` is where a point is on the screenshot, in % of it: [left, top, width, height].
// The screenshots are in assets/guide/, named after the screen's key, and show a made-up company.
const shots = import.meta.glob('../assets/guide/*.webp', { eager: true, query: '?url', import: 'default' })
const shot = (key) => shots[`../assets/guide/${key}.webp`]

export const GUIDE_CHAPTERS = [
  {
    title: 'Get Started', icon: 'flag', screens: [
      {
        key: 'sign-in', title: 'Sign in', image: shot('sign-in'),
        intro: 'Use the email and password your administrator gave you.',
        points: [
          { title: 'Your email and password', text: 'Type the email and password you were given. Both are needed. Click the eye to check what you typed, and look for the Caps Lock warning if your password isn’t accepted.', at: [61.46, 38.84, 30.56, 19.11] },
          { title: 'Sign In', text: 'Takes you to the companies you belong to. If you have forgotten your password, ask your administrator to set a new one: it can’t be reset from this page.', at: [61.46, 62.06, 30.56, 5.56] },
        ],
        tip: 'Only tick Remember Me on your own computer: it keeps you signed in for 14 days.',
      },
      {
        key: 'companies', title: 'Open your company', image: shot('companies'),
        intro: 'Every shirt, photo and report belongs to a company.',
        points: [
          { title: 'Open a company', text: 'Click a company’s card to open its shirts, photo libraries and results. If you belong to more than one, you can switch at any time with the arrows button beside your initials.', at: [2.65, 25.78, 23.15, 32.35] },
          { title: 'New Company', text: 'Only site administrators see this button. Give the company a name and you become its Company Admin. You can then add its people, logo and colours.', at: [83.66, 14.83, 12.02, 5.56] },
        ],
        tip: 'Nothing is shared between companies, so keep separate businesses separate.',
      },
      {
        key: 'menu', title: 'Find your way around', image: shot('menu'),
        intro: 'The top bar is the same on every page inside a company.',
        points: [
          { title: 'The main areas', text: 'Shirts lists every shirt you are working on. Photo Libraries holds your match photos. Results lists every search that has been run. Settings has the company’s details, colours, team and AI key.', at: [47.07, 0.44, 34.45, 8.11] },
          { title: 'Your account', text: 'Click your initials to open your profile or sign out. Your profile is where you change your password and save your signature. If you belong to more than one company, an arrows button beside your initials opens the list to switch between them.', at: [91.79, 1, 5.56, 6] },
          { title: 'Help Guide', text: 'Opens this guide from any page, and is on the sign-in page too. On a phone or small screen it is just the book icon.', at: [81.94, 1.22, 9.99, 5.56] },
          { title: 'New Shirt', text: 'Starts a new shirt and takes you through six steps: details, photos, match photos, results, grading and documents. A shirt you grade by hand skips the match photos and results. You can leave part-way and carry on later.', at: [85.84, 18.78, 9.84, 5.56] },
          { title: 'A shirt in the list', text: 'Click anywhere on the line to open that shirt at the step it has got to. Status shows what it needs next, and Grade shows the grade it was last issued with. Use the search box and status list above to find one. The two small buttons beside New Shirt switch between this list and a grid of pictures.', at: [2.72, 42.06, 94.56, 8.33] },
        ],
        tip: 'No grade beside a shirt? Its report hasn’t been issued yet.',
      },
      {
        key: 'settings-ai', title: 'Connect the AI', image: shot('settings-ai'),
        intro: 'The AI needs your company’s own Claude API key before it can search. A Company Admin does this once.',
        points: [
          { title: 'The AI tab', text: 'Open Settings in the top bar, then choose AI. If a key has already been saved, this page says so and shows its last few characters and the date it was added.', at: [69.72, 32.06, 6.08, 6.44] },
          { title: 'How Do I Get A Key?', text: 'Opens instructions for creating a key on the Claude Platform: sign in, set up billing, create the key and copy it. The key is only shown once there, so copy it straight away.', at: [3.83, 68.17, 14.76, 5.56] },
          { title: 'Paste the key', text: 'Paste the whole key, which starts with sk-ant-. It is stored encrypted and never shown again. Treat it like a password: don’t email it or put it in a document.', at: [3.83, 58.61, 45.14, 9.56] },
          { title: 'Save Key', text: 'Everyone in the company can then study shirts and run searches. To change the key later, paste a new one here and save again.', at: [39.52, 68.17, 9.46, 5.56] },
        ],
        tip: 'Usage is billed to your own Anthropic account. Each search shows an estimate first, and its cost afterwards.',
      },
      {
        key: 'settings-brand', title: 'Add your logo and colours', image: shot('settings-brand'),
        intro: 'Your brand appears on your pages, reports and certificates.',
        points: [
          { title: 'Upload Logo', text: 'Choose a file, or drop it onto the box, then crop it if you need to. A PNG with a clear background, at least 400 pixels wide, looks best. JPEG and WebP also work, up to 5 MB.', at: [3.83, 26.17, 11.05, 5.56] },
          { title: 'Pick two colours', text: 'Primary is used for buttons, links and headings, and for the grade and borders on the report and certificate. Secondary is the bar at the top of each page and of the report. You can also pick colours from your logo or use a ready-made pair.', at: [3.83, 52.39, 44.5, 9.56] },
          { title: 'Save Colours', text: 'The certificate and report beside the colours show them on an example shirt as you choose. Nobody else sees them until you press this. Undo Changes goes back to the saved ones. Reports already issued use the new colours too, on their verify page and in new downloads.', at: [37.09, 82.51, 11.25, 5.56] },
        ],
        tip: 'Colours that would be hard to read are adjusted for you.',
      },
      {
        key: 'settings-members', title: 'Add your team', image: shot('settings-members'),
        intro: 'Everyone you add shares the same shirts, photos and reports.',
        points: [
          { title: 'The Members tab', text: 'Lists everyone in the company, with their email, the date they joined and their role. A Company Admin can change someone’s role here, or remove them.', at: [59.84, 32.06, 10.57, 6.44] },
          { title: 'Add Member', text: 'Type the person’s email and choose their role. They need an account first, so ask a site administrator to create one if they don’t have it. Users work on shirts, libraries and reports. Company Admins can also change the settings.', at: [85.01, 41.17, 11.16, 5.56] },
        ],
        tip: 'Users can look at the settings, but only Company Admins can change them.',
      },
      {
        key: 'signature', title: 'Save your signature', image: shot('signature'),
        intro: 'A report can’t be issued without a signature that has a full name and job title. It is under My Profile.',
        points: [
          { title: 'Add Signature', text: 'Draw your signature, or upload a photo or scan of it on white paper: the paper background is removed for you. Then enter your full name and job title, because both are needed to sign off a report.', at: [84.35, 31.89, 11.81, 5.56] },
          { title: 'Your saved signature', text: 'You can keep several, such as a full signature and initials. The default is chosen for you on new reports, and you can pick another one each time. Use the pencil to change the name or job title.', at: [35.72, 43.72, 20.06, 23.22] },
        ],
        tip: 'Do this before your first report, so nothing holds you up at the end.',
      },
    ],
  },
  {
    title: 'Add A Shirt', icon: 'checkroom', screens: [
      {
        key: 'customer-details', title: 'Start with the customer', image: shot('customer-details'),
        intro: 'Step 1 begins with who the shirt is being checked for.',
        points: [
          { title: 'The six steps', text: 'This bar shows where you are. A tick means a step is complete, and you can click it to go back and change something. A padlock means an earlier step has to be finished first.', at: [2.65, 8.33, 94.7, 11.74] },
          { title: 'The sections of step 1', text: 'Customer Details comes first, then the shirt and the inspection questions. Each section gets a tick when it is complete and unlocks the next one. You can go back to any of them.', at: [4.39, 40.5, 17.36, 53.31] },
          { title: 'The customer', text: 'Enter their first name, surname, email address, phone number and address. All five are needed. They stay with the shirt for your company to see, and aren’t sent to the AI or printed on the report.', at: [23.07, 48.95, 71.09, 25.11] },
          { title: 'Continue', text: 'Opens the next section, Shirt Details. If something is missing or an email address isn’t right, it is marked in red so you can correct it.', at: [79.73, 77.06, 15.88, 6] },
        ],
        tip: 'Check the email address with the customer: you will need it to send them their report.',
      },
      {
        key: 'shirt-details', title: 'Fill in the shirt’s details', image: shot('shirt-details'),
        intro: 'These details decide which players the AI looks at in the match photos.',
        points: [
          { title: 'Choose the service', text: 'Full authentication gives a grade, a report and a certificate. A quick opinion is a written view based on the shirt alone, with no grade. Signature only checks the signature and doesn’t grade the shirt.', at: [4.39, 23.61, 91.22, 6.44] },
          { title: 'Photo match or by hand', text: 'Photo Match searches match photos for the shirt. Choose Grade Manually for an older shirt that has no match photos: the search is skipped, and you set the grade yourself in the Grading step.', at: [4.39, 32.94, 91.22, 6.44] },
          { title: 'Team and kit', text: 'Choose club or national team, then start typing to find it. Use the season the shirt was made for, not the year it was bought. The kit, maker and sleeve length rule out photos that can’t be this shirt.', at: [23.07, 55.39, 71.08, 17.11] },
          { title: 'The player', text: 'Enter the name and squad number as they were that season. The name on the back fills itself in from the player’s name. Change it if the shirt says something different, such as initials or a nickname.', at: [23.07, 75.62, 71.09, 12.78] },
        ],
        tip: 'Sleeve length matters: a long-sleeved shirt rules out every short-sleeved photo.',
      },
      {
        key: 'look-for', title: 'Tell the AI what to look for', image: shot('look-for'),
        intro: 'This is the most important box in the whole process.',
        points: [
          { title: 'Describe the marks', text: 'Say what makes this shirt different from every other copy, how big the mark is and exactly where it is. Mud, stains, pulls, repairs and cracked print are best. The AI checks these first, in every photo.', at: [26.4, 35.84, 65.53, 13.56] },
          { title: 'Title', text: 'The name used for this shirt in your lists. Leave it blank and one is made from the team, season, kit and player. You can change it later.', at: [23.07, 61.14, 71.09, 11.33] },
          { title: 'The other sections', text: 'After this come the game, the shirt’s condition, whether it is genuine, where it came from and any signature. Each one unlocks when the one before it is filled in, and you can go back to any of them.', at: [4.39, 21.89, 17.36, 53.31] },
        ],
        tip: '“Brown stain the size of a coin under the last letter of the sponsor” beats “some mud”. Badge position counts for little, because it is nearly the same on every shirt.',
      },
      {
        key: 'questions', title: 'Answer the inspection questions', image: shot('questions'),
        intro: 'What you see with the shirt in your hands. The AI never answers these for you.',
        points: [
          { title: 'Work down the list', text: 'The sections are listed in order, and each gets a tick when it is complete. Click one to go back to it. Questions marked with a star must be answered before you can continue.', at: [4.39, 32.83, 17.36, 53.31] },
          { title: 'Washed or not', text: 'Ask the owner if you aren’t sure, because this limits the grade. An unwashed shirt that is photo-matched can reach 10 or 10★. A washed one can reach 9 at best, however good the photos are.', at: [24.18, 46.28, 34.92, 10.89] },
          { title: 'Wear', text: 'Choose None if you see no wear. Signs Of Wear means there is some, but not clearly from a match. Clear Match Wear means it plainly comes from being played in.', at: [24.18, 63.39, 69.97, 10.89] },
          { title: 'Save & Continue', text: 'Moves you to the next section, or the next step. Your answers are saved as you give them, so nothing is lost if you close the page.', at: [83.09, 93.22, 13.15, 6] },
        ],
        tip: 'You can answer these while a search is running.',
      },
      {
        key: 'photos', title: 'Add photos of the shirt', image: shot('photos'),
        intro: 'Step 2. The AI learns the shirt from these.',
        points: [
          { title: 'Choose the view first', text: 'Pick the side you are about to add, such as Front, Back or Sleeve, before you choose the files. The AI then compares the front of your shirt with the front in the match photos, and so on.', at: [4.39, 42.05, 13.89, 7.33] },
          { title: 'Add Photos', text: 'Choose several files at once, or drag them onto the page. They wait under Ready To Upload, where you can click one to crop it to just the shirt. Then press Upload.', at: [18.42, 42.72, 10.58, 6] },
          { title: 'Photo Check', text: 'Checks each photo’s size, sharpness and lighting, and tells you if a useful view is missing. It costs nothing. Fixing what it lists gives the AI more to work with, but you can carry on without doing so.', at: [4.39, 50.05, 91.22, 11.67] },
          { title: 'Each photo', text: 'The star makes a photo the shirt’s picture in your lists, and the cross removes it. If you see a Check badge, hover over it to read the problem, then add a better photo if you can.', at: [4.39, 62.39, 15.32, 28.18] },
        ],
        tip: 'Take a close-up of every mark you described, in soft daylight and without flash.',
      },
    ],
  },
  {
    title: 'Match Photos', icon: 'image_search', screens: [
      {
        key: 'folders', title: 'Set up your folders', image: shot('folders'),
        intro: 'Before you open the site, sort the match photos on your computer: one folder for the shirt, and inside it one folder for each game.',
        points: [
          { title: 'Your drive', text: 'Choose the drive you keep your photos on and make one folder there for all your match photos, such as Match Photos. Keeping them together makes them easier to find and back up.', at: [3.68, 26.22, 26.94, 5.33] },
          { title: 'One folder for the shirt', text: 'Inside it, make a folder for the shirt and name it after the player, shirt and season. This is the folder you will add to veriworn, and its name is suggested as the library’s name.', at: [3.68, 34.67, 26.94, 5.33] },
          { title: 'One folder for each game', text: 'Inside the shirt’s folder, make one folder for each game, such as Everton Away. All the games should be from the same season as the shirt. Results are grouped by these names, so make them clear.', at: [32.36, 19.11, 62.71, 20.46] },
        ],
        tip: 'Windows doesn’t allow a / in a folder name, so use 2023-24 there. You can type 2023/24 when you name the library.',
      },
      {
        key: 'folder-photos', title: 'Put each game’s photos in its folder', image: shot('folder-photos'),
        intro: 'A mix of photos gives the AI more to compare.',
        points: [
          { title: 'Open a game’s folder', text: 'Copy in the photos from that game and no other. A photo in the wrong folder is shown under the wrong game in the results, and could lead to the wrong match on the report.', at: [3.68, 43.11, 26.94, 5.33] },
          { title: 'Action shots', text: 'Photos of the player running, kicking or tackling are useful. Other players can be in the picture too. What matters is that the shirt is sharp and large enough to see its details.', at: [53.54, 19.11, 20.35, 25.36] },
          { title: 'The back', text: 'Include some from behind. They show the name and number, which help the AI find the right player, and any marks on the back of the shirt.', at: [32.36, 45.81, 20.35, 25.36] },
          { title: 'Zoomed in', text: 'Close-ups show mud, pulls and cracked print best, and these are the strongest proof. Use the largest version of each photo you can get, because small copies lose the detail.', at: [53.54, 45.81, 20.35, 25.36] },
        ],
        tip: 'Three or more photos that clearly show the shirt’s marks give it a chance of 10★.',
      },
      {
        key: 'add-photos', title: 'Add the folder to veriworn', image: shot('add-photos'),
        intro: 'Go to Photo Libraries and press Add Photos.',
        points: [
          { title: 'Drop the shirt’s folder here', text: 'Drag the shirt’s folder from File Explorer onto this box, not the game folders one by one. A summary shows how many photos and games were found. Check it, then press Add.', at: [32.96, 33.38, 34.08, 22.53] },
          { title: 'Name the library', text: 'Type a name you will recognise later, such as the player, shirt and season. If you leave it blank, the folder’s name is used.', at: [32.96, 21.06, 34.08, 9.05] },
          { title: 'Check the games', text: 'Every folder inside the shirt’s folder becomes a game, with its number of photos beside it. Open a game to see its photos, remove any you don’t want or set which side each one shows.', at: [32.96, 64.66, 34.08, 18.86] },
          { title: 'Upload And Index', text: 'Copies the photos into veriworn and gets them ready to search. Keep the page open until it finishes. Your own files stay where they are and aren’t changed.', at: [54.41, 89, 12.63, 5.26] },
        ],
        tip: 'Open a game in the list to set which side of the shirt each photo shows.',
      },
      {
        key: 'libraries', title: 'Find your library', image: shot('libraries'),
        intro: 'Your folders are now one library, ready to search.',
        points: [
          { title: 'The library', text: 'Each library has a card with a few of its photos, how many photos and games it holds, and when it was added. Check that the number of games matches the number of folders you made.', at: [2.65, 29.72, 23.36, 39.67] },
          { title: 'Browse', text: 'Opens every photo in the library, so you can check them before you search. Be careful with the bin: it removes the library, its photos in veriworn and any results made from them.', at: [3.42, 63.06, 8.26, 5.11] },
        ],
        tip: 'You can use the same library for more than one shirt.',
      },
      {
        key: 'browse', title: 'Check the photos', image: shot('browse'),
        intro: 'Every photo from every folder is here, in one library.',
        points: [
          { title: 'The library’s name', text: 'Make sure you have the right library open. The number beside the name is how many photos it holds, and should match the number in your folders.', at: [12.57, 10.33, 22.85, 4.22] },
          { title: 'A photo', text: 'The name under each photo is the game it came from, taken from its folder. Click the photo to see it larger and move through the others.', at: [62.38, 19.64, 12.59, 26.81] },
          { title: 'Which side it shows', text: 'Choose Front, Back, Sleeve and so on for each photo. It is saved straight away. A photo with no side set is compared with the whole shirt, which is less exact.', at: [12.64, 68.38, 12.45, 4.56] },
        ],
        tip: 'If a photo is under the wrong game, move it to the right folder and add the folder again as a new library.',
      },
      {
        key: 'library-images', title: 'Choose what to search', image: shot('library-images'),
        intro: 'Step 3. Pick the photos for this shirt. A shirt you grade by hand doesn’t have this step. The games should all be from the same season as the shirt.',
        points: [
          { title: 'Upload Your Own Photos', text: 'Choose this if the photos aren’t in a library yet. You drop in the same kind of folder, with one folder for each game, and it is saved as a set you can use again.', at: [4.46, 35.39, 45.89, 6] },
          { title: 'Use A Saved Set', text: 'Choose this if you have already added the photos under Photo Libraries. Nothing has to be uploaded again.', at: [49.65, 35.39, 45.89, 6] },
          { title: 'Saved Photo Set', text: 'Pick the library for this shirt by name. Choose the one with the games you think the shirt was worn in: a smaller, well-chosen set is quicker and cheaper to search.', at: [4.39, 42.17, 91.22, 9.56] },
          { title: 'Photo Views', text: 'Shows every photo in the set with its game. Check the side under each one and set any that are missing, so the front is compared with the front and the back with the back.', at: [4.74, 51.17, 90.53, 4.67] },
        ],
        tip: 'Already searched? The green line at the top says which results the photos belong to. Continue goes back to them. Search These Photos Again starts a new search straight away.',
      },
      {
        key: 'start-search', title: 'Check the cost and start', image: shot('start-search'),
        intro: 'Nothing is spent until you press Start Analysis.',
        points: [
          { title: 'AI Model', text: 'Sonnet is a good balance and is chosen to begin with. Opus is the most accurate and costs the most. Haiku is the cheapest, but the least reliable on small details.', at: [4.39, 64.94, 91.22, 9.56] },
          { title: 'Advanced', text: 'Economy Mode costs less but takes longer. Stop At This Cost lets you set a limit in US dollars: when the search has spent that much, it stops and writes up what it has found so far.', at: [4.39, 75.16, 91.22, 5.78] },
          { title: 'Estimated cost', text: 'A likely range for the photos you chose. The real cost depends on how many players in your kit appear in them. Photos already checked for this shirt are reused for free.', at: [4.39, 81.61, 91.22, 9] },
          { title: 'Start Analysis', text: 'Starts the search and begins spending. You can leave the page or answer the inspection questions while it works. The results appear under step 4 when it has finished.', at: [84.3, 93.22, 11.94, 6] },
        ],
        tip: 'Economy Mode is on to begin with: cheaper, but it can take from minutes to a few hours. Turn it off when you need results in minutes.',
      },
    ],
  },
  {
    title: 'Results', icon: 'fact_check', screens: [
      {
        key: 'results', title: 'Read the results', image: shot('results'),
        intro: 'Step 4. The games are listed with the closest match first.',
        points: [
          { title: 'The headline', text: 'Names the game with the most matching features. It is the AI’s suggestion, not a decision. It doesn’t count towards the grade until you confirm it in step 5.', at: [4.67, 37.47, 90.67, 4.6] },
          { title: 'The numbers', text: 'How many photos were searched, how many times a player who could be yours was found, how many games they came from, how many details were checked, and what the search cost.', at: [4.67, 46.4, 90.67, 9.83] },
          { title: 'The closest game', text: 'Games are in order, closest first. The line shows how many of your shirt’s features matched and in how many photos. Click it to open the photos and the evidence for each one.', at: [3.83, 71.79, 92.34, 7.97] },
          { title: 'Details', text: 'Lists each feature that matched in this game and what the AI saw. Use it for a quick summary before you look at the photos themselves.', at: [86.32, 73.33, 6.87, 4.89] },
        ],
        tip: 'One photo that shows nothing useful doesn’t count against the game. The other photos still count.',
      },
      {
        key: 'evidence', title: 'Look at the evidence', image: shot('evidence'),
        intro: 'Every mark is shown on your shirt and in the match photo, side by side.',
        points: [
          { title: 'The match photo', text: 'Each numbered circle is a feature of your shirt, drawn where the AI found it. The same number is used on every photo, so you can follow one mark through the whole game.', at: [5.64, 34.26, 24.31, 29.44] },
          { title: 'The marks', text: 'Your shirt is on the left of each card and the match photo is on the right. Look for the same shape, in the same place, at the same size. The label in the corner gives the current answer.', at: [30.22, 37.24, 64.14, 21.49] },
          { title: 'Your answer', text: 'Tick for a match, half circle for a partial match, cross for no match and question mark if you can’t tell. Your answer replaces the AI’s, and the results are worked out again straight away.', at: [30.85, 53.73, 9.86, 4] },
          { title: 'Compare with my shirt', text: 'Opens the match photo and your own photo side by side at full size, where you can zoom in on one mark at a time. Use it whenever the small pictures don’t settle it.', at: [17.54, 35.04, 11.91, 4.35] },
        ],
        tip: 'Mud, rips and cracked print are the strongest proof, because no two shirts share them.',
      },
      {
        key: 'compare', title: 'Compare up close', image: shot('compare'),
        intro: 'The best place to settle a doubtful mark.',
        points: [
          { title: 'Match photo', text: 'Scroll to zoom, drag to move and double-click to zoom in or out. You can drag a circle to move it, or drag its edge to change its size.', at: [7.71, 20.99, 36.39, 53.11] },
          { title: 'Your photo', text: 'Shows the photo of your shirt where this mark is clearest. It zooms in the same way, so you can bring both to the same size and compare the shape.', at: [44.51, 20.99, 36.39, 53.11] },
          { title: 'Pick a mark', text: 'Each number is one feature. Click it and both photos zoom to that mark. Hover over a number to read what it is. The colour shows the current answer.', at: [81.32, 16.32, 10.97, 74.57] },
          { title: 'Give your answer', text: 'Choose Match, Partial match, No match or Unverifiable. Partial and unverifiable count neither for nor against the shirt. Mud and stains only count once you confirm them yourself.', at: [64.75, 81.7, 15.25, 6.7] },
          { title: 'Redraw Circle', text: 'Press this, then press on the middle of the mark and drag outwards. Zoom in first to be more exact. The circle is used on the report too, so it is worth getting right.', at: [33.68, 16.77, 10.42, 4.22] },
        ],
        tip: 'Edit Text changes the wording shown for the mark, so you can put it in your own words.',
      },
    ],
  },
  {
    title: 'Grading', icon: 'workspace_premium', screens: [
      {
        key: 'confirm', title: 'Confirm the game', image: shot('confirm'),
        intro: 'Step 5. Only what you confirm counts towards the grade.',
        points: [
          { title: 'Confirm the whole game', text: 'Press Confirm if you agree the shirt was worn in this game. Its photos then count as matches in the grade and the report. Press it again to undo it.', at: [69.02, 19.74, 7.11, 4.16] },
          { title: 'Check each photo', text: 'Each photo shows how many details match, how many are unique to this shirt and whether anything is clearly different. Two unique matches are needed. Click a detail to look at it up close.', at: [6.47, 24.58, 87.06, 16.44] },
          { title: 'Confirm one photo', text: 'Turn this on for each photo you agree with, and off for any that isn’t your shirt. A player can wear more than one shirt in a game, so one photo that doesn’t fit won’t rule out the others.', at: [81.85, 30.03, 10.77, 5.56] },
          { title: 'No Game Matches', text: 'Use this if none of the games is right. The shirt is then graded on its wear and where it came from, and can reach 8 at best. You can undo it, or confirm a game later.', at: [79.58, 84.33, 13.67, 6] },
        ],
        tip: 'The link beside Confirm picks only the photos that already meet the photo rule.',
      },
      {
        key: 'grade', title: 'See the grade', image: shot('grade'),
        intro: 'The grade updates as you confirm photos and answer questions.',
        points: [
          { title: 'The confirmed match', text: 'Shows the game you confirmed and how many photos support it. Check that it is the right game, because it is printed on the report and the certificate.', at: [5.57, 42.28, 88.86, 8.56] },
          { title: 'The grade panel', text: 'Gives the grade and a short reason, with the facts behind it: the photo match, whether the shirt was washed and what documents there are. It changes as soon as you change an answer.', at: [3.76, 80.72, 92.47, 12.72] },
          { title: 'The scale', text: 'X is a fail, A is Authentic, then 8, 9, 10 and 10★. A padlock means that grade is out of reach for this shirt. Hover over it to see why, such as the shirt having been washed.', at: [63.53, 84.42, 29.86, 5.33] },
          { title: 'Continue To Documents', text: 'Takes you to the report and certificate. If you can’t press it, confirm a game or choose No Game Matches first, and answer any questions still marked as needed.', at: [79.66, 93.22, 16.58, 6] },
        ],
        tip: '10★ needs three or more confirmed photos and an unwashed shirt. One or two photos give 10.',
      },
      {
        key: 'by-hand', title: 'Grade an older shirt by hand', image: shot('by-hand'),
        intro: 'For a shirt with no match photos. Choose Grade Manually at the top of step 1, and this is what the Grading step shows.',
        points: [
          { title: 'Choose the grade', text: 'Pick the grade you are giving the shirt, from 10★ to Authentic. Choose Fail if it doesn’t pass: it then gets no grade, report or certificate.', at: [5.57, 23.28, 88.86, 13.11] },
          { title: 'Say what it is based on', text: 'Write as much as you need, such as the labels, the print and any letters that came with it. It is printed on the report as the key evidence. For a shirt that fails, say why: that is kept with its grading.', at: [6.4, 40.5, 87.2, 14.44] },
          { title: 'Photos and links', text: 'Add photos or web addresses that back up the grade, such as a period photo or an auction listing, with a few words on what each one shows. They are printed on the report and shown on its verify page.', at: [5.57, 71.39, 88.86, 18.78] },
        ],
        tip: 'The report and certificate say the shirt was manually graded and not photo-matched, so a buyer always knows.',
      },
      {
        key: 'grading-guide', title: 'Show customers what grades mean', image: shot('grading-guide'),
        intro: 'A page anyone can open, at /grading-guide or from any report’s verify page.',
        points: [
          { title: 'What each grade means', text: 'Each grade has its own card with what the shirt needs to earn it, from 10★ Iconic down to Authentic. Below are signatures, what happens if a shirt doesn’t pass, and what limits a grade.', at: [19.51, 39.91, 60.97, 59.64] },
        ],
        tip: 'Send the link to a customer before they send you a shirt, so they know what to expect.',
      },
    ],
  },
  {
    title: 'Report And Certificate', icon: 'verified', screens: [
      {
        key: 'sign-off', title: 'Sign off the report', image: shot('sign-off'),
        intro: 'Step 6. Fill in where the hologram goes on the shirt (it is required), then read the report through before you issue it.',
        points: [
          { title: 'Photos or links', text: 'Show Photos prints the matched photos beside your shirt with the matching marks circled. Show Links lists the web addresses you enter for the photos instead of printing them.', at: [4.39, 40.39, 91.22, 8.89] },
          { title: 'Preview Report', text: 'Opens the report as the customer will see it. Check the player, season, game, grade and photos. If something is wrong, go back to that step and correct it before you issue.', at: [82.02, 56.28, 12.27, 6] },
          { title: 'Sign Off & Issue Both', text: 'Choose your saved signature and press Issue. The report and its certificate are issued together as v.1, under one reference, and later changes to the shirt don’t alter them.', at: [80.68, 34.16, 14.94, 6] },
        ],
        tip: 'Press photos may need a licence before you print them. Show Links avoids that.',
      },
      {
        key: 'finished', title: 'See it finished', image: shot('finished'),
        intro: 'The finished certificate opens as soon as you issue.',
        points: [
          { title: 'Your certificate', text: 'The front of the certificate, exactly as it will print, with its grade and new reference. Check it over while it is in front of you.', at: [22.85, 21.45, 54.31, 61.76] },
          { title: 'Certificate PDF and Report PDF', text: 'Save each one to your computer, ready to print or send to the customer.', at: [22.85, 84.55, 22.79, 5.56] },
          { title: 'Copy Link', text: 'Copies the address of the customer’s page, so you can paste it into an email or message.', at: [45.63, 84.55, 9.84, 5.56] },
          { title: 'Customer’s Page', text: 'Opens the page the QR code leads to, so you see what the customer will see.', at: [55.47, 84.55, 12.86, 5.56] },
        ],
        tip: 'You can close this safely: everything on it is also in the green box on the Documents step.',
      },
      {
        key: 'issued', title: 'Share the links and PDFs', image: shot('issued'),
        intro: 'Once issued, a green box at the top of step 6 has everything in one place.',
        points: [
          { title: 'The links', text: 'The first opens the certificate and report together, and is the page the QR code opens. The other two go straight to the certificate or the report.', at: [4.11, 32.92, 91.78, 22] },
          { title: 'Copy Link', text: 'Copies that address, ready to paste into an email or message. Anyone with it can open the page without signing in.', at: [85.49, 34.36, 9.42, 5.11] },
          { title: 'Download PDF', text: 'Saves the certificate or the report as a PDF. Only issued documents can be downloaded, so a draft can’t be sent by mistake.', at: [83.41, 41.36, 11.5, 5.11] },
          { title: 'Re-issue Both', text: 'Use this after you change something. It updates the report and the certificate together: the reference stays the same and the version goes up, from v.1 to v.2.', at: [84.03, 67.4, 11.58, 6] },
        ],
        tip: 'If the box says the draft has changed, the links still show the last issued version until you re-issue.',
      },
      {
        key: 'certificate', title: 'Check the certificate', image: shot('certificate'),
        intro: 'It is made from the issued report, so the two always agree.',
        points: [
          { title: 'Front and back', text: 'The front shows the player, the grade, the matched game and your signature. The back says how to check it. They sit side by side on a large screen, and one above the other on a phone. The QR code opens a page with the certificate and the full report.', at: [4.39, 38.76, 91.25, 51.79] },
          { title: 'Download Certificate', text: 'Saves both sides as one PDF, sized for A4 landscape. It has the same reference and version as the report, so keep or send the two together.', at: [80.62, 31.52, 14.99, 6] },
        ],
        tip: 'Its look is set under Settings > Certificate Template.',
      },
      {
        key: 'previous', title: 'Get an earlier version', image: shot('previous'),
        intro: 'Nothing is lost when you re-issue.',
        points: [
          { title: 'Previous Versions', text: 'Click this line in the green box to open it. It appears once a report has been issued more than once.', at: [4.11, 54.92, 91.78, 6.8] },
          { title: 'Each version', text: 'Shows its version number, its grade, and when it was issued and by whom.', at: [5.08, 65.89, 67.88, 5.78] },
          { title: 'Its PDFs', text: 'Download the certificate or report with the grade and facts it had then, in your current logo and colours. The QR code on an old copy opens the latest version, with the history below it.', at: [73.1, 66.22, 21.81, 5.11] },
        ],
        tip: 'Send customers the latest version. Earlier ones are for your records.',
      },
      {
        key: 'verify', title: 'What the customer sees', image: shot('verify'),
        intro: 'The QR code on the report and the certificate opens this page. No sign-in is needed.',
        points: [
          { title: 'It’s genuine', text: 'Shows who issued it, a photo of the shirt, its grade, the reference, the version and who signed it. A buyer should check that these match the shirt in their hands.', at: [20.9, 11, 58.19, 58.72] },
          { title: 'The certificate', text: 'Download it as a PDF, or press View to go to it further down the page.', at: [20.9, 70.39, 28.89, 16.03] },
          { title: 'The report', text: 'The same for the full report, with all of its evidence. If it has been re-issued, the version history below it shows every version and its grade.', at: [50.21, 70.39, 28.89, 16.03] },
        ],
        tip: 'No QR code to hand? Go to /verify and type in the reference from the report, certificate or hologram label.',
      },
    ],
  },
  {
    title: 'Advanced', icon: 'tune', screens: [
      {
        key: 'more', title: 'Get more from the results', image: shot('more'),
        intro: 'Extra tools at the top of a results page.',
        points: [
          { title: 'More', text: 'Opens a small menu with the options you need less often, including the AI Log and writing the summary again. What you see depends on your role.', at: [46.29, 18.78, 7.66, 5.56] },
          { title: 'AI Log', text: 'Lists every request sent to the AI for this search, with its answer and cost. It is useful if you want to know why the AI said something. Only Company Admins can open it.', at: [31.03, 23.89, 22.92, 8.4] },
          { title: 'Run Again From Scratch', text: 'Studies the shirt again and checks every photo again, reusing nothing. It costs a full search. Your old results and decisions are kept, and the new ones get their own number.', at: [53.81, 18.78, 16.24, 5.56] },
          { title: 'Evidence Pack', text: 'Downloads the checked photos, your shirt photos and spreadsheets of every finding as one zip file. Send it to a buyer, an auction house or an independent expert who wants to check the work.', at: [69.92, 18.78, 11.88, 5.56] },
        ],
        tip: 'Only added a few photos? Start a normal search instead: photos already checked are reused for free.',
      },
      {
        key: 'app-style', title: 'Change how the pages look', image: shot('app-style'),
        intro: 'Company Admins can restyle the pages everyone in the company sees.',
        points: [
          { title: 'App Style', text: 'Change the shape and style of the buttons, the step bar and the menu, and see each change as you make it.', at: [25.91, 32.06, 9.45, 6.44] },
          { title: 'Save Style', text: 'Nobody else sees your changes until you press this. Undo Changes goes back to the style you last saved.', at: [86.08, 93.56, 10.09, 5.56] },
        ],
        tip: 'Standard Look puts everything back.',
      },
      {
        key: 'templates', title: 'Change the report and certificate', image: shot('templates'),
        intro: 'Company Admins can change the wording, fonts and small print.',
        points: [
          { title: 'The two templates', text: 'One tab is for the report and the other for the certificate. The reference prefix, such as TM-, is on the report’s tab and is used for both.', at: [34.66, 32.06, 25.87, 6.44] },
          { title: 'The preview', text: 'Shows the real report or certificate, filled in for an example shirt, and changes as you type. Both tabs use the same example shirt. Scroll inside it to see every page.', at: [50.49, 43.84, 46.86, 55.72] },
          { title: 'Save Templates', text: 'Saves both templates. They are also used for documents already issued, on their verify page and in new downloads. The grade and facts on those never change.', at: [36.55, 40.06, 12.4, 5.56] },
        ],
        tip: 'The Older Report Builder section only affects reports made with that builder, so you can usually leave it alone.',
      },
      {
        key: 'step-help', title: 'Get help on any step', image: shot('step-help'),
        intro: 'Every setup step has its own short guide.',
        points: [
          { title: 'The step’s guide', text: 'Press Guide at the top of any step to open its help beside your work. It explains each part of that step, and has a link that opens this guide at the matching page.', at: [70.56, 7.44, 29.17, 92.11] },
        ],
        tip: 'The small question mark beside a section opens the guide for just that section.',
      },
    ],
  },
]

/** Every screen in order, each with its chapter's title. */
export const GUIDE_SCREENS = GUIDE_CHAPTERS.flatMap((c) => c.screens.map((s) => ({ ...s, chapter: c.title })))

/** The guide screen for each setup step, for the link in that step's own guide. */
export const GUIDE_FOR_STEP = { details: 'customer-details', photos: 'photos', images: 'library-images', result: 'results', grading: 'confirm', documents: 'sign-off' }
