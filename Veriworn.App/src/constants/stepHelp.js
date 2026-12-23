// Help for each step of the shirt setup: a short tip shown above the step, and a longer guide for the help drawer.
// Keys match the step keys in ShirtOnboardingPage.vue.
export const stepHelp = {
  details: {
    icon: 'checkroom',
    tip: { title: 'Accurate Details Mean A Sharper Search', text: 'Every match photo is checked against the club, season, kit and player you give here, so the more exact they are, the better the matches.' },
    title: 'Shirt Details',
    intro: 'Tell us who the shirt is for and what it is. The shirt’s details steer the whole analysis: the AI reads your photos with them in mind and checks every candidate match photo against them.',
    sections: [
      {
        heading: 'Before You Start', icon: 'contact_mail',
        points: [
          'Customer Details comes first, and every field in it is required. Only your company sees it.',
          'Choose the service: Full Authentication, Quick Opinion or Signature Only.',
          'Choose Grade Manually for an older shirt with no match photos. The photo search is skipped, and you set the grade yourself in the Grading step.',
        ],
      },
      {
        heading: 'Team And Kit', icon: 'shield',
        points: [
          'Choose Club or National Team first: it decides which list the team dropdown offers.',
          'Start typing to search the team. If it isn’t listed you can add your own, but picking from the list keeps the kit colours and country.',
          'Season is the season the shirt was made for, not when it was bought.',
          'Kit, Manufacturer and Sleeves narrow the search further: a long-sleeved away shirt rules out every short-sleeved home shirt in the photos.',
        ],
      },
      {
        heading: 'The Player', icon: 'person',
        points: [
          'Enter the player’s name and squad number exactly as they were for that season.',
          'Nameset is the name printed on the back. It fills itself in from the player’s name; change it if the shirt says something else.',
          'If other ways of printing the name are likely (a double-barrelled surname, initials), they are offered as chips below: click one to use it.',
        ],
      },
      {
        heading: 'What Should The AI Look For?', icon: 'travel_explore',
        points: [
          'The most important field here, and required: the AI checks these things first, in every photo.',
          'Describe what makes this shirt different from every other copy, and say exactly where it is: “brown stain the size of a coin under the last letter of the sponsor” beats “some mud”.',
          'Best: mud and stains, rips and pulls, peeling or cracked print, and where a random pattern crosses a letter or badge.',
          'How the badge lines up with the sponsor counts for little, because it is nearly the same on every shirt.',
          'You can add anything else that helps, such as repairs or the game you think it is from. Keep personal details out of it.',
        ],
      },
      {
        heading: 'Title', icon: 'edit_note',
        points: [
          'Title: leave it blank and one is built from the details, e.g. 2003/04 Arsenal Home — Henry #14.',
        ],
      },
      {
        heading: 'The Questionnaire', icon: 'quiz',
        points: [
          'Once the shirt is created, the inspection questions follow the customer’s and shirt’s details, one section at a time: condition, authenticity, provenance and signature.',
          'Answers save as you go. Questions marked * are required before you can continue.',
          'Each section unlocks once the one before it is filled in. Use Continue to move on, and the section list to go back.',
        ],
      },
    ],
    tips: ['Not sure of a detail? Fill in what you know: the photos are read too, and you can change anything later.'],
  },

  photos: {
    icon: 'photo_library',
    tip: { title: 'Better Photos Mean Better Matching', text: 'Sharp, evenly lit photos of every side give the AI more detail to compare against match photos. Close-ups of marks and repairs are the strongest evidence.' },
    title: 'Shirt Photos',
    intro: 'These photos are how the AI learns this particular shirt. Everything it finds in the match photos is compared against what it can see here.',
    sections: [
      {
        heading: 'What To Photograph', icon: 'photo_camera',
        points: [
          'The whole front and the whole back.',
          'Both sides and both sleeves, including any sleeve patches.',
          'Close-ups of the name, number, club badge, sponsor and manufacturer logo.',
          'The collar, cuffs and the size and wash labels.',
          'Anything unique: stains, pulls, repairs, misprinted letters, wear on the numbers. These are what tell one shirt from another identical one.',
        ],
      },
      {
        heading: 'How To Take Them', icon: 'light_mode',
        points: [
          'Lay the shirt flat on a plain background, or hang it straight.',
          'Use soft, even daylight. Avoid flash: it causes glare on printed names and numbers.',
          'Fill the frame with the shirt, and keep the camera square on rather than at an angle.',
          'Use the full resolution of your camera, with no filters or heavy editing.',
        ],
      },
      {
        heading: 'After Adding Them', icon: 'crop',
        points: [
          'Set the View for each photo (Front, Back, Sleeve…) so the right photos are compared with each other.',
          'Click a photo to crop it to just the shirt before uploading.',
          'Star a photo to make it the shirt’s thumbnail.',
          'Photos marked Check have a problem the photo check spotted, such as being small, blurred or dark. Hover over the badge to see what.',
        ],
      },
    ],
    tips: ['You can come back and add more photos at any time, then run a new analysis.'],
  },

  images: {
    icon: 'image_search',
    tip: { title: 'Choose The Right Match Photos', text: 'Pick photos from the games you think the shirt was worn in. A focused set is faster and cheaper to search than every photo you have.' },
    title: 'Library Images',
    intro: 'Choose the match photos to search. Each one is checked for this shirt, and any candidate is compared with your shirt detail by detail.',
    sections: [
      {
        heading: 'Choosing Photos', icon: 'photo_library',
        points: [
          'Upload new match photos, or pick a Saved Photo Set from Photo Libraries.',
          'High-resolution photos where the player’s back (name and number) or the front badge and sponsor are visible give the best results.',
          'The games should all be from the same season as the shirt.',
          'Several photos from different angles of the same game help confirm a match.',
          'If you already have results, Continue goes back to them. Search These Photos Again starts a new search of the same photos straight away.',
        ],
      },
      {
        heading: 'The Analysis', icon: 'smart_toy',
        points: [
          'AI Model: the model used to study the shirt, check each candidate and write the report. Stronger models are more thorough and cost more.',
          'Economy Mode (on by default, under Advanced) uses cheaper batch processing. It can take from minutes to a few hours, so it suits overnight runs. Turn it off for a full analysis in minutes.',
          'The estimate shows what the run is likely to cost before you start it.',
          'Stop At This Cost: optional. When the run has spent this much, it stops and writes the report from what it found so far.',
        ],
      },
    ],
    tips: ['The analysis runs in the background. You can answer the questionnaire on step 1 while it works.'],
  },

  result: {
    icon: 'fact_check',
    tip: { title: 'Review The Evidence', text: 'Each candidate photo is checked detail by detail. Confirm the matches you agree with: only confirmed games count towards the grade.' },
    title: 'Results',
    intro: 'Where the shirt was found in the match photos, and the evidence behind each match.',
    sections: [
      {
        heading: 'Reading The Results', icon: 'travel_explore',
        points: [
          'Results are grouped by game. The closest match is the game with the most of your shirt’s details matching.',
          'Each photo lists the details it checked (name, number, patches, marks…) and whether each one matches.',
          'A unique mark (a stain or repair) matching is much stronger evidence than a kit detail every shirt in the squad shares.',
        ],
      },
      {
        heading: 'Confirming Matches', icon: 'task_alt',
        points: [
          'Confirm the photos you agree show this shirt, and reject the ones that don’t.',
          'Grading needs at least one confirmed game, or the No Game Matches choice if none of them is right.',
          'If the analysis failed, go back to Library Images and start it again.',
        ],
      },
    ],
    tips: ['The candidate in the footer updates as you confirm and reject photos.'],
  },

  grading: {
    icon: 'workspace_premium',
    tip: { title: 'How The Grade Is Worked Out', text: 'The grade comes from your questionnaire answers and the confirmed photo match. Anything that limits it is shown on the grade ladder.' },
    title: 'Grading',
    intro: 'Check the photo match from the results and the grade it gives with your questionnaire answers.',
    sections: [
      {
        heading: 'The Grade', icon: 'military_tech',
        points: [
          'The grade ladder shows where the shirt sits and what caps it, such as a missing document or an unanswered question.',
          'Passed means the shirt can be graded. Failed means something rules a grade out: the reason is shown with it.',
          'Human Review is flagged when an answer or the evidence needs a person to look again.',
        ],
      },
      {
        heading: 'Improving It', icon: 'trending_up',
        points: [
          'Answer every required question on step 1.',
          'Add provenance documents (letters, statements) on step 1 if you have them.',
          'More confirmed match photos strengthen the photo match.',
        ],
      },
      {
        heading: 'Grading By Hand', icon: 'edit_note',
        points: [
          'For older shirts with no match photos: choose Grade Manually at the top of step 1. Library Images and Results are skipped.',
          'Choose Fail if the shirt doesn’t pass, and say why. It then gets no grade, report or certificate.',
          'Set the grade here and say what it is based on. The questionnaire still has to be answered.',
          'Add photos and links that back the grade up, such as a period photo or an auction listing. They are printed on the report’s evidence page.',
          'The report and certificate are still produced. They say the shirt was manually graded and not photo-matched.',
        ],
      },
    ],
    tips: [],
  },

  documents: {
    icon: 'history_edu',
    tip: { title: 'Check Before You Issue', text: 'Issuing signs off the report and freezes it under its reference. Make sure the grade and evidence are right first.' },
    title: 'Documents',
    intro: 'Sign off and issue the authentication report, then download it and the certificate of authenticity.',
    sections: [
      {
        heading: 'Issuing', icon: 'verified',
        points: [
          'The report is filled from the grade and its evidence.',
          'A named person signs it off. Issuing freezes it under its reference, so later changes don’t alter it.',
          'The certificate always goes with the report on screen. Issuing or re-issuing does both, under the same reference and version.',
          'The finished certificate opens as soon as you issue, with its PDFs and a link to send the customer.',
        ],
      },
      {
        heading: 'After Issuing', icon: 'share',
        points: [
          'The green box at the top has every link to the issued certificate and report, ready to copy, and their PDFs.',
          'The QR code on either one opens a page that shows both. The customer can download them there, without signing in.',
          'Changed something? Re-issue Both keeps the reference and moves the version up, from v.1 to v.2.',
          'Open Previous Versions in the green box to download a certificate or report as it was issued before.',
        ],
      },
    ],
    tips: [],
  },

  report: {
    icon: 'description',
    tip: { title: 'Build The Final Report', text: 'Choose what the report shows, check the grade, then sign it and generate the documents.' },
    title: 'Report',
    intro: 'Put together the report the customer receives.',
    sections: [
      {
        heading: 'Building It', icon: 'build',
        points: [
          'Choose which games and photos to include. Excluded games are left out of the report and the candidate match.',
          'Check the grade and the wording before signing.',
          'Generate the documents once you are happy: they can be downloaded and shared.',
        ],
      },
    ],
    tips: [],
  },
}

// Guides for each section of the step 1 questionnaire. Keys match the section keys in Questionnaire.vue.
export const sectionHelp = {
  shirt: {
    icon: 'checkroom',
    tip: { title: 'Accurate Details Mean A Sharper Search', text: 'Every match photo is checked against these details, so the more exact they are, the better the matches.' },
    title: 'Shirt Details',
    intro: 'What the shirt is: team, season, kit and player. These steer the analysis and appear on the report.',
    sections: [
      {
        heading: 'Team, Kit And Player', icon: 'shield',
        points: [
          'Choose Club or National Team, then search for the team. Picking from the list keeps its kit colours and country.',
          'Season is the season the shirt was made for. Kit, Manufacturer and Sleeves narrow the search further.',
          'Nameset fills itself in from the player’s name. Change it if the back of the shirt says something else.',
        ],
      },
      {
        heading: 'Size On The Label', icon: 'straighten',
        points: [
          'Pick the size printed on the shirt’s size label. It is shown on the report.',
          'Choose Unknown if there is no label or it can’t be read.',
        ],
      },
      {
        heading: 'Pattern Falls Differently', icon: 'texture',
        points: [
          'Turn this on only for kits such as camouflage or sublimated designs, where the pattern sits differently on every shirt.',
          'Only then do pattern details count as unique evidence when matching photos.',
        ],
      },
    ],
    tips: ['Spend the most time on What Should The AI Look For?: the clearer it is, the better the matches.'],
  },

  customer: {
    icon: 'contact_mail',
    tip: { title: 'Keep The Customer With The Shirt', text: 'Record who the shirt is being checked for, so you know who to contact about it.' },
    title: 'Customer Details',
    intro: 'Who the shirt is being checked for, and how to reach them. It comes first, and all of it is required.',
    sections: [
      {
        heading: 'Filling It In', icon: 'person',
        points: [
          'Add the customer’s first name, surname, email address, phone number and address.',
          'Every field has to be filled in, with a valid email address and phone number, before the next section unlocks.',
        ],
      },
      {
        heading: 'Who Sees It', icon: 'lock',
        points: ['Only people in your company. It isn’t sent to the AI or shown on the report.'],
      },
    ],
    tips: [],
  },

  opinion: {
    icon: 'rate_review',
    tip: { title: 'A Written Opinion Only', text: 'A quick opinion is based on photos of the shirt alone: no match photos, no grade and no certificate.' },
    title: 'Quick Opinion',
    intro: 'Your view on whether the shirt is the correct player-spec version for the claimed player and season.',
    sections: [
      {
        heading: 'Answering', icon: 'thumb_up',
        points: [
          'Consistent With Player Spec: nothing seen suggests it is anything other than what is claimed.',
          'Concerns Found: list each concern, one per line. Each one becomes a line of the written opinion.',
        ],
      },
    ],
    tips: ['To get a grade and certificate, change the service at the top of the questionnaire to Full Authentication.'],
  },

  claim: {
    icon: 'assignment',
    tip: { title: 'What The Customer Claims', text: 'Record the game and competition the customer says the shirt is from. If 2 or more photos of a declared game contradict the shirt and no photo matches, the shirt fails.' },
    title: 'Game Details',
    intro: 'What the customer says about the shirt, and which search results are graded.',
    sections: [
      {
        heading: 'The Declared Game', icon: 'stadium',
        points: [
          'Answer Yes if the customer named a game. If you answer No, the shirt is still checked against every game in the results.',
          'Pick the game from the results, or type the one the customer named. It can be entered before any analysis has run.',
          'The date fills itself in from the photo captions when you pick a game they date. You can also set it yourself.',
        ],
      },
      {
        heading: 'Competition And Results', icon: 'emoji_events',
        points: [
          'Competition is required and shown on the report. If it isn’t in the list, an admin can add it under Admin, Reference Data.',
          'Results Whose Photos Are Graded: which analysis the photo match comes from. Usually the latest one.',
        ],
      },
    ],
    tips: [],
  },

  prechecks: {
    icon: 'fact_check',
    tip: { title: 'Does It Fit The Claim?', text: 'Check the shirt against what was declared. Any No sends the shirt to human review.' },
    title: 'Pre-checks',
    intro: 'Quick checks that the shirt is consistent with the declared club, season, player and game.',
    sections: [
      {
        heading: 'The Checks', icon: 'checklist',
        points: [
          'Club or country, season and kit, manufacturer and design, and sleeve length against the declared game photos.',
          'Name and number against the declared player.',
          'Competition patches and one-off prints correct for the competition and date.',
        ],
      },
      {
        heading: 'Answering', icon: 'help_outline',
        points: [
          'Yes when it clearly fits, No when it clearly doesn’t, Can’t Tell when you can’t be sure from what you have.',
          'A No is never final on its own: it flags the shirt for a person to review.',
        ],
      },
    ],
    tips: [],
  },

  condition: {
    icon: 'local_laundry_service',
    tip: { title: 'From The Shirt In Your Hands', text: 'Condition comes from your physical inspection, never from the AI. Whether it was washed limits the top grade.' },
    title: 'Condition',
    intro: 'Whether the shirt has been washed, and what wear can be seen on it.',
    sections: [
      {
        heading: 'Washed Or Unwashed', icon: 'water_drop',
        points: [
          'Unwashed: 10★ or 10 is possible when the shirt is photo-matched.',
          'Washed: the highest possible grade is 9.',
        ],
      },
      {
        heading: 'Wear', icon: 'sports_soccer',
        points: [
          'None: no wear can be seen.',
          'Signs Of Wear: some wear can be seen, but not clearly from a match.',
          'Clear Match Wear: wear that clearly comes from being played in.',
        ],
      },
    ],
    tips: [],
  },

  authenticity: {
    icon: 'verified_user',
    tip: { title: 'Genuine, Player Spec, Unchanged', text: 'Is it a genuine player-spec shirt, and has anything been changed since the match? Alterations are always disclosed.' },
    title: 'Authenticity',
    intro: 'Is the shirt genuine and player spec, and has anything changed since the match?',
    sections: [
      {
        heading: 'Genuine And Player Spec', icon: 'verified',
        points: [
          'Genuine Shirt With Correct Details: an official shirt, with details that are right for it.',
          'Confirmed Player Spec: the version made for players, correct for the player and season, rather than a replica.',
        ],
      },
      {
        heading: 'Alterations And Inconsistencies', icon: 'build',
        points: [
          'List anything changed after the match, one per line: a replaced patch, reprinted name or number, a repaired seam.',
          'Any alteration rules out 10★ and 10, so the shirt is graded 9 at best.',
          'Use Other Details That Don’t Fit for anything not covered by the pre-checks that doesn’t fit the claimed season, game or player.',
        ],
      },
    ],
    tips: [],
  },

  provenance: {
    icon: 'history_edu',
    tip: { title: 'A Customer’s Word Is Not Provenance', text: 'Only documents count. Tick every one supplied, or None Supplied.' },
    title: 'Provenance',
    intro: 'The documents that show where the shirt came from, and whether they fit the evidence.',
    sections: [
      {
        heading: 'Documents Supplied', icon: 'description',
        points: [
          'Tick every document supplied: letter, signed statement, club or kit-staff record, auction record with history, or a photo of the player with the shirt.',
          'Choose None Supplied if there are none. It answers the question without counting as documented provenance.',
          'Turn on The Documents Link The Shirt To A Specific Game if they name a game, and enter that game.',
        ],
      },
      {
        heading: 'Does It Fit?', icon: 'link',
        points: [
          'The Provenance Fits The Evidence: whether what the documents say agrees with the shirt and the photo match.',
          'Add anything else about where the shirt came from in Provenance Notes.',
        ],
      },
    ],
    tips: ['You can upload the documents themselves in the Documents card below the questionnaire.'],
  },

  inspection: {
    icon: 'search',
    tip: { title: 'Optional, But Strengthens The Report', text: 'Each check you add becomes a row of the report’s inspection table.' },
    title: 'Physical Inspection',
    intro: 'A record of what you checked on the shirt, for the report’s inspection table.',
    sections: [
      {
        heading: 'The Checks', icon: 'checklist',
        points: [
          'Add the usual checks with one click, such as wash and size labels, construction and fabric, name and number, badges and patches.',
          'For each, record what you found and whether it is as expected.',
        ],
      },
      {
        heading: 'Label Location', icon: 'verified',
        points: [
          'Where The Label Is Fixed: where the authentication label is attached, e.g. “inside wash label”. It is shown with the report reference.',
        ],
      },
    ],
    tips: [],
  },

  signature: {
    icon: 'draw',
    tip: { title: 'A Result Of Its Own', text: 'A signature gets its own result, shown beside the grade. It never raises or lowers the grade.' },
    title: 'Signature',
    intro: 'Whether the shirt is signed, and if the signature was checked, the result and who checked it.',
    sections: [
      {
        heading: 'Answering', icon: 'gesture',
        points: [
          'Choose Signed or Not Signed.',
          'If the signature check was bought, record the result and the authenticator’s name. Both are needed to complete the section.',
          'For the Signature Only service, only the signature is graded: the shirt itself is not.',
        ],
      },
    ],
    tips: [],
  },
}
