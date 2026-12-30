/* Caring Heart Vision Foundation - Public App */
(() => {
  const $ = (s, r=document) => r.querySelector(s);
  const $$ = (s, r=document) => Array.from(r.querySelectorAll(s));
  const state = { lang: localStorage.getItem('chvf_lang') || 'en', settings: {}, programs: [], projects: [], events: [], news: [], stories: [], impact: [], leadership: [], products: [], reports: [], cart: {} };

  const T = {
    en: {
      'nav.home':'Home','nav.about':'About','nav.programs':'Programs','nav.projects':'Projects','nav.impact':'Impact','nav.events':'Events','nav.news':'News','nav.store':'Store','nav.contact':'Contact','nav.donate':'Donate','nav.partner':'Partner With Us','nav.partnerShort':'Partner','nav.volunteer':'Volunteer','nav.getInvolved':'Get Involved',
      'hero.eyebrow':'Mbeya, Tanzania • Est. 26 December 2025','hero.title1':'From Our Heart','hero.title2':'to Their Hands.','hero.lead':'Caring Heart Vision Foundation is a humanitarian non-profit dedicated to restoring dignity, hope, and opportunity for vulnerable children, people with disabilities, and communities in need.','hero.cta1':'Donate Now','hero.ctaPartner':'Partner With Us','hero.cta2':'Become a Volunteer','hero.trust1t':'Community-Led','hero.trust1d':'Rooted in Mbeya','hero.trust2t':'Compassion in Action','hero.trust2d':'Serving with dignity','hero.trust3t':'Accountable & Transparent','hero.trust3d':'Every gift matters',
      'intro.badge':'Founded with a vision to serve with love and compassion.','intro.eyebrow':'Who We Are','intro.title':'A caring heart can change a life.','intro.lead':'Caring Heart Vision Foundation was established in Mbeya, Tanzania to bring practical help and genuine compassion to people facing hardship.','intro.p1':'We believe every person deserves dignity, care, and the chance to thrive. Through our programs we support orphaned and vulnerable children, people living with disabilities, families in crisis, and communities that need a helping hand.','intro.p2':'Our work is guided by love, accountability, and a commitment to real, lasting impact — from our heart to their hands.','intro.cta':'Learn More About Us',
      'val.love':'Love & Compassion','val.dignity':'Dignity & Respect','val.accountability':'Accountability','val.unity':'Unity & Community',
      'programs.eyebrow':'Our Programs','programs.title':'How we serve our community','programs.lead':'Focused programs that respond to real needs with compassion, dignity, and practical support.','programs.viewall':'View All Programs','programs.pageTitle':'Compassion in action, program by program.','programs.pageLead':'Each program is designed to meet real needs with dignity, practical support, and lasting care.','programs.aboutProgram':'About this program','programs.objectives':'Objectives','programs.target':'Target Beneficiaries','programs.activities':'Key Activities','programs.support':'Support This Program',
      'impact.eyebrow':'Our Impact','impact.title':'Making a difference, together','impact.note':'Figures shown are verified by the foundation and updated as our work grows.','impact.pageTitle':'Transparency you can trust.','impact.pageLead':'We are committed to honest reporting. The figures below reflect verified information approved by the foundation.','impact.reportingTitle':'Reporting & accountability','impact.reportingText':'Impact figures are published only after internal review. Each statistic includes a source and reporting period. Financial and activity reports will be published here as they become available.',
      'projects.eyebrow':'Projects & Activities','projects.title':'Action that brings hope','projects.lead':'From outreach visits to community support, our projects turn compassion into real change.','projects.viewall':'See All Projects','projects.pageTitle':'Real work. Real care. Real impact.','projects.pageLead':'Explore our ongoing, completed, and planned projects serving communities across Mbeya and beyond.',
      'donate.eyebrow':'Give With Love','donate.ctaTitle':"Your kindness can change someone's story today.",'donate.ctaLead':'Every contribution — big or small — helps us reach vulnerable children, families, and communities with the support they deserve.','donate.ctaBtn':'Donate Now','donate.partnerBtn':'Partner With Us','donate.pageTitle':"Your gift becomes someone's hope.",'donate.pageLead':'Support our work through a donation, pledge, or in-kind contribution. Every gift is handled with care and accountability.','donate.detailsEyebrow':'Donation Details','donate.howTo':'How to give','donate.method':'Mobile Money (M-Pesa / etc.)','donate.nameLabel':'Payment Name','donate.locationLabel':'Location','donate.noteTitle':'Important:','donate.noteText':' After sending your donation, please submit the form so our team can confirm and record it. This website does not automatically verify mobile money payments. Submissions are reviewed by an administrator and marked as verified/approved only after confirmation.','donate.otherWays':'Other ways to support','donate.way1':'In-kind donations (food, clothing, school supplies, hygiene items)','donate.way2':'Sponsoring a child, activity, or community outreach','donate.way3':'Partnering as an organization, church, or business','donate.way4':'Volunteering your time and skills','donate.formEyebrow':'Donation / Pledge Form','donate.formTitle':'Submit a donation pledge or confirmation','donate.kind':'Submission type','donate.amount':'Amount (TZS)','donate.methodLabel':'Payment method','donate.evidence':'Payment reference / evidence note (optional)','donate.submit':'Submit Donation',
      'news.eyebrow':'News & Stories','news.title':'Stories from the heart of our work','news.lead':'Updates, stories, and moments that show the impact of compassion in action.','news.viewall':'All News & Stories','news.pageTitle':'Updates from the field.','news.pageLead':'News, announcements, and stories of hope from our community work.','news.latest':'Latest News','news.storiesTitle':'Stories of Hope',
      'events.eyebrow':'Events & Campaigns','events.title':'Join us in making a difference','events.lead':'Be part of our upcoming charity events, outreach activities, and community campaigns.','events.viewall':'View All Events','events.pageTitle':'Gathering for good.','events.pageLead':'Join our charity events, outreach activities, and fundraising campaigns.',
      'newsletter.eyebrow':'Stay Connected','newsletter.title':'Walk this journey with us.','newsletter.lead':'Subscribe to receive updates about our programs, events, and the lives being touched through your support.','newsletter.btn':'Subscribe',
      'form.name':'Your name (optional)','form.email':'Email address','form.fullName':'Full name *','form.phone':'Phone number','form.location':'Location','form.message':'Message','form.note':'Note (optional)','form.consent':'I agree to be contacted by Caring Heart Vision Foundation regarding this submission.',
      'involved.eyebrow':'Get Involved','involved.title':'Be the reason someone smiles today.','involved.lead':'Volunteer your time and skills to help our programs grow. There is a place for you here.','involved.volEyebrow':'Volunteer','involved.volTitle':'Volunteer registration','involved.interests':'Areas of interest','involved.skills':'Skills / experience','involved.availability':'Availability','involved.motivation':'Why do you want to volunteer?','involved.volSubmit':'Submit Application','involved.moreEyebrow':'Other Ways to Take Part','involved.moreTitle':'Choose the path that fits you','involved.more1':'Give a donation or pledge to support our work directly.','involved.more2':'Partner with us as an organization, church, business, or sponsor.','involved.more3':'Your time and skills make a lasting difference in our community.','involved.partnerEyebrow':'Partnership','involved.partnerTitle':'Partnership / sponsorship inquiry','involved.orgName':'Organization / individual name *','involved.contactPerson':'Contact person','involved.partnerType':'Partnership type','involved.partnerSubmit':'Send Inquiry',
      'partner.eyebrow':'Build With Us','partner.pageTitle':'Let us make a lasting difference together.','partner.pageLead':'We welcome partnerships, sponsorships, memberships, and campaign collaborations with organizations, churches, businesses, and individuals who share our mission.','partner.infoEyebrow':'Ways to Partner','partner.infoTitle':'How we work together','partner.way1':'Organizational and church partnerships for programs and outreach','partner.way2':'Sponsorship of a child, activity, or community project','partner.way3':'Membership and campaign collaboration','partner.way4':'In-kind support, expertise, or shared resources','partner.noteTitle':'How it works:','partner.noteText':' Submit this inquiry and our team will review it and get in touch to discuss next steps. Partnership inquiries are reviewed by an administrator; no commitment is created automatically.','partner.otherTitle':'Looking for a different way to help?','partner.formEyebrow':'Partnership Inquiry Form',
      'leadership.crumb':'Leadership','leadership.eyebrow':'Leadership & Team','leadership.title':'The people behind the mission.','leadership.lead':'Our leadership is committed to serving with integrity, compassion, and accountability.','leadership.noteTitle':'Note:','leadership.noteText':' Leadership profiles shown here are published by the foundation. For official inquiries, please contact us directly.',
      'store.eyebrow':'Support Shop','store.title':'Shop to support the mission.','store.lead':'Every purchase helps fund our programs and community outreach. Place an order and our team will contact you to confirm payment and delivery.','store.orderEyebrow':'Place an Order','store.orderTitle':'Your order details','store.paymentNote':'Payment is confirmed manually by our team after you place the order. We will contact you with payment instructions.','store.placeOrder':'Place Order',
      'contact.eyebrow':'CONTACT US','contact.title':"We're here to help you serve with compassion.",'contact.lead':'Have a question, want to partner, volunteer, or support our work in Mbeya? Reach out and our team will respond with care.','contact.details':'Contact details','contact.detailsEyebrow':'Contact details','contact.phoneLabel':'Call Us','contact.phoneNote':'Speak with our team about support, partnerships, or programs.','contact.emailLabel':'Email Us','contact.emailNote':'Share your question or tell us how you would like to help.','contact.locationLabel':'Our Office / Location','contact.hoursLabel':'Response Time','contact.hoursValue':'Monday – Saturday','contact.hoursNote':'We aim to respond as soon as possible.','contact.sendMessage':'Send us a message','contact.formEyebrow':'Send Us a Message','contact.formLead':'Fill in the form and our team will get back to you shortly.','contact.privacyNote':'We handle your information with care and only use it to respond to your inquiry.','contact.subject':'Subject','contact.send':'Send Message','contact.trust1':'Friendly Support','contact.trust2':'Quick Response','contact.trust3':'Safe & Confidential','contact.trust4':'Community-Focused','contact.subjectGeneral':'General Inquiry','contact.subjectDonation':'Donation Support','contact.subjectVolunteer':'Volunteering','contact.subjectPartnership':'Partnership / Sponsorship','contact.subjectProgram':'Program Support','contact.subjectOther':'Other','contact.faqEyebrow':'Before You Reach Out','contact.faqTitle':'Quick answers to common questions.','contact.faq1q':'How quickly will you respond?','contact.faq1a':'We aim to respond as soon as possible. Response time may vary depending on message volume and field activities.','contact.faq2q':'Can I visit or partner with the foundation?','contact.faq2a':'Yes. Contact us to discuss partnerships, volunteering, visits, or program support, and we will guide you on the next steps.','contact.faq3q':'How can I support your work?','contact.faq3a':'You can donate, volunteer, partner with us, or support a specific program. Use the form and choose the subject that fits your need.','contact.faq4q':'Do you confirm donations automatically?','contact.faq4a':'No. Donation submissions are reviewed and confirmed manually by our team for accountability and transparency.',
      'footer.tagline':'A humanitarian foundation in Mbeya, Tanzania, serving vulnerable communities with love, dignity, and accountability.','footer.quickLinks':'Quick Links','footer.getInvolved':'Get Involved','footer.contact':'Contact','footer.rights':'All rights reserved.','footer.privacy':'Privacy Policy','footer.terms':'Terms','footer.safeguarding':'Child Safeguarding',
      'filters.allStatuses':'All statuses','filters.ongoing':'Ongoing','filters.completed':'Completed','filters.planned':'Planned','filters.allCategories':'All categories',
      'about.eyebrow':'About the Foundation','about.title':'Rooted in compassion. Driven by purpose.','about.lead':'Caring Heart Vision Foundation is a humanitarian non-profit organization based in Mbeya, Tanzania, committed to serving vulnerable people with dignity, love, and accountability.','about.storyEyebrow':'Our Story','about.storyTitle':'A vision born from the heart.','about.storyP1':'Caring Heart Vision Foundation was established on <strong>26 December 2025</strong> in Mbeya, Tanzania. It was founded on a simple but powerful belief: that every person deserves to be seen, valued, and supported.','about.storyP2':'From orphaned children to people living with disabilities, from families in hardship to communities in need, we exist to extend a caring hand and a hopeful heart. Our work is grounded in real community needs and guided by compassion, integrity, and unity.','about.storyP3':'We are growing step by step — building programs, forming partnerships, and creating a foundation of trust that will serve generations to come.','about.visionTitle':'Our Vision','about.visionText':'A compassionate society where every vulnerable person — children, people with disabilities, and families in need — lives with dignity, hope, and opportunity.','about.missionTitle':'Our Mission','about.missionText':'To serve vulnerable communities in Mbeya and beyond through compassionate programs, practical support, and partnerships that restore hope and transform lives.','about.valuesEyebrow':'Our Core Values','about.valuesTitle':'The heart behind everything we do','about.v1':'We lead with love and treat every person with genuine care.','about.v2':'We honor the worth of every human being we serve.','about.v3':'We steward resources responsibly and act with transparency.','about.v4':'We believe lasting change happens when we work together.','about.objEyebrow':'Our Objectives','about.objTitle':'What we are working toward','about.obj1':'Support orphaned and vulnerable children with care, protection, and access to education.','about.obj2':'Promote inclusion and practical support for people living with disabilities.','about.obj3':'Provide humanitarian assistance to families and communities facing hardship.','about.obj4':'Conduct community and prison outreach that restores dignity and hope.','about.obj5':'Build partnerships that strengthen sustainable community impact.','about.obj6':'Operate with transparency, accountability, and safeguarding at the center.','about.areasTitle':'Areas of Intervention','about.areasLead':'Our work focuses on the most pressing needs in our community.',
      'area.children':'Children & Youth','area.childrenv':'Care & Education','area.disability':'Disability Inclusion','area.disabilityv':'Support & Dignity','area.prison':'Prison Outreach','area.prisonv':'Hope & Humanity','area.community':'Community Outreach','area.communityv':'Relief & Empowerment','area.humanitarian':'Humanitarian Aid','area.humanitarianv':'Practical Assistance'
    },
    sw: {
      'nav.home':'Nyumbani','nav.about':'Kuhusu','nav.programs':'Miradi','nav.projects':'Miradi ya Utekelezaji','nav.impact':'Athari','nav.events':'Matukio','nav.news':'Habari','nav.store':'Duka','nav.contact':'Wasiliana','nav.donate':'Changia','nav.partner':'Shirikiana Nasi','nav.partnerShort':'Shirikiana','nav.volunteer':'Kujitolea','nav.getInvolved':'Shiriki',
      'hero.eyebrow':'Mbeya, Tanzania • Ilianzishwa 26 Desemba 2025','hero.title1':'Kutoka Moyoni Mwetu','hero.title2':'Hadi Mikononi Mwao.','hero.lead':'Caring Heart Vision Foundation ni taasisi isiyo ya kibiashara ya kibinadamu iliyojitolea kurudisha utu, matumaini, na fursa kwa watoto walio katika mazingira magumu, watu wenye ulemavu, na jamii zinazohitaji msaada.','hero.cta1':'Changia Sasa','hero.ctaPartner':'Shirikiana Nasi','hero.cta2':'Jitolee Kujitolea','hero.trust1t':'Inayoongozwa na Jamii','hero.trust1d':'Imekita Mizizi Mbeya','hero.trust2t':'Huruma kwa Vitendo','hero.trust2d':'Tunahudumia kwa utu','hero.trust3t':'Uwajibikaji na Uwazi','hero.trust3d':'Kila msaada una maana',
      'intro.badge':'Ilianzishwa kwa dira ya kuhudumia kwa upendo na huruma.','intro.eyebrow':'Sisi ni Nani','intro.title':'Moyo wa huruma unaweza kubadilisha maisha.','intro.lead':'Caring Heart Vision Foundation ilianzishwa Mbeya, Tanzania ili kuleta msaada wa vitendo na huruma ya kweli kwa watu wanaokabiliwa na ugumu.','intro.p1':'Tunaamini kila mtu anastahili utu, huduma, na nafasi ya kustawi. Kupitia programu zetu tunawasaidia watoto yatima na walio hatarini, watu wenye ulemavu, familia zilizo katika shida, na jamii zinazohitaji mkono wa msaada.','intro.p2':'Kazi yetu inaongozwa na upendo, uwajibikaji, na ahadi ya athari ya kweli na endelevu — kutoka moyoni mwetu hadi mikononi mwao.','intro.cta':'Jifunze Zaidi Kuhusu Sisi',
      'val.love':'Upendo na Huruma','val.dignity':'Utu na Heshima','val.accountability':'Uwajibikaji','val.unity':'Umoja na Jamii',
      'programs.eyebrow':'Programu Zetu','programs.title':'Jinsi tunavyohudumia jamii yetu','programs.lead':'Programu zinazolenga mahitaji halisi kwa huruma, utu, na msaada wa vitendo.','programs.viewall':'Tazama Programu Zote','programs.pageTitle':'Huruma kwa vitendo, programu kwa programu.','programs.pageLead':'Kila programu imeundwa kukidhi mahitaji halisi kwa utu, msaada wa vitendo, na huduma endelevu.','programs.aboutProgram':'Kuhusu programu hii','programs.objectives':'Malengo','programs.target':'Walengwa','programs.activities':'Shughuli Muhimu','programs.support':'Unga Mkono Programu Hii',
      'impact.eyebrow':'Athari Zetu','impact.title':'Kuleta tofauti, pamoja','impact.note':'Takwimu zinaonyeshwa baada ya kuthibitishwa na taasisi na husasishwa kadri kazi yetu inavyokua.','impact.pageTitle':'Uwazi unaoweza kuaminiwa.','impact.pageLead':'Tumejitolea kutoa taarifa za kweli. Takwimu zilizo hapa zinaonyesha taarifa zilizothibitishwa na kuidhinishwa na taasisi.','impact.reportingTitle':'Taarifa na uwajibikaji','impact.reportingText':'Takwimu za athari huchapishwa baada ya mapitio ya ndani. Kila takwimu ina chanzo na kipindi cha taarifa. Ripoti za kifedha na shughuli zitachapishwa hapa zitakapopatikana.',
      'projects.eyebrow':'Miradi na Shughuli','projects.title':'Vitendo vinavyoleta matumaini','projects.lead':'Kutoka ziara za huduma hadi msaada wa jamii, miradi yetu hubadilisha huruma kuwa mabadiliko halisi.','projects.viewall':'Tazama Miradi Yote','projects.pageTitle':'Kazi halisi. Huruma halisi. Athari halisi.','projects.pageLead':'Gundua miradi yetu inayoendelea, iliyokamilika, na iliyopangwa inayohudumia jamii Mbeya na kwingineko.',
      'donate.eyebrow':'Toa Kwa Upendo','donate.ctaTitle':'Wema wako unaweza kubadilisha hadithi ya mtu leo.','donate.ctaLead':'Kila mchango — mdogo au mkubwa — hutusaidia kuwafikia watoto walio hatarini, familia, na jamii kwa msaada wanaostahili.','donate.ctaBtn':'Changia Sasa','donate.partnerBtn':'Shirikiana Nasi','donate.pageTitle':'Zawadi yako inakuwa tumaini la mtu.','donate.pageLead':'Unga mkono kazi yetu kupitia mchango, ahadi, au msaada wa vifaa. Kila zawadi hushughulikiwa kwa uangalifu na uwajibikaji.','donate.detailsEyebrow':'Maelezo ya Mchango','donate.howTo':'Jinsi ya kutoa','donate.method':'Pesa ya Simu (M-Pesa / n.k.)','donate.nameLabel':'Jina la Malipo','donate.locationLabel':'Mahali','donate.noteTitle':'Muhimu:','donate.noteText':' Baada ya kutuma mchango wako, tafadhali jaza fomu ili timu yetu ithibitishe na kurekodi. Tovuti hii haithibitishi malipo ya simu kiotomatiki. Maombi hupitiwa na msimamizi na kuwekewa alama ya kuthibitishwa/kuidhinishwa baada ya uhakiki.','donate.otherWays':'Njia nyingine za kusaidia','donate.way1':'Msaada wa vifaa (chakula, nguo, vifaa vya shule, vifaa vya usafi)','donate.way2':'Kudhamini mtoto, shughuli, au huduma ya jamii','donate.way3':'Kushirikiana kama taasisi, kanisa, au biashara','donate.way4':'Kujitolea muda na ujuzi wako','donate.formEyebrow':'Fomu ya Mchango / Ahadi','donate.formTitle':'Wasilisha ahadi au uthibitisho wa mchango','donate.kind':'Aina ya uwasilishaji','donate.amount':'Kiasi (TZS)','donate.methodLabel':'Njia ya malipo','donate.evidence':'Kumbukumbu ya muamala / maelezo (hiari)','donate.submit':'Wasilisha Mchango',
      'news.eyebrow':'Habari na Hadithi','news.title':'Hadithi kutoka moyoni mwa kazi yetu','news.lead':'Taarifa, hadithi, na matukio yanayoonyesha athari ya huruma kwa vitendo.','news.viewall':'Habari na Hadithi Zote','news.pageTitle':'Taarifa kutoka uwanjani.','news.pageLead':'Habari, matangazo, na hadithi za matumaini kutoka kazi zetu za jamii.','news.latest':'Habari Mpya','news.storiesTitle':'Hadithi za Matumaini',
      'events.eyebrow':'Matukio na Kampeni','events.title':'Jiunge nasi kuleta tofauti','events.lead':'Shiriki katika matukio yetu ya hisani, shughuli za huduma, na kampeni za jamii.','events.viewall':'Tazama Matukio Yote','events.pageTitle':'Tukikusanyika kwa wema.','events.pageLead':'Jiunge na matukio yetu ya hisani, shughuli za huduma, na kampeni za uchangishaji.',
      'newsletter.eyebrow':'Kaa Karibu','newsletter.title':'Tembea nasi katika safari hii.','newsletter.lead':'Jiandikishe kupokea taarifa kuhusu programu zetu, matukio, na maisha yanayoguswa kupitia msaada wako.','newsletter.btn':'Jiandikishe',
      'form.name':'Jina lako (hiari)','form.email':'Barua pepe','form.fullName':'Jina kamili *','form.phone':'Namba ya simu','form.location':'Mahali','form.message':'Ujumbe','form.note':'Maelezo (hiari)','form.consent':'Nakubali kuwasiliana na Caring Heart Vision Foundation kuhusu uwasilishaji huu.',
      'involved.eyebrow':'Shiriki','involved.title':'Kuwa sababu ya mtu kutabasamu leo.','involved.lead':'Jitolee muda na ujuzi wako kusaidia programu zetu kukua. Kuna nafasi yako hapa.','involved.volEyebrow':'Ujitoleaji','involved.volTitle':'Usajili wa kujitolea','involved.interests':'Maeneo ya kupenda','involved.skills':'Ujuzi / uzoefu','involved.availability':'Upatikanaji','involved.motivation':'Kwa nini unataka kujitolea?','involved.volSubmit':'Wasilisha Ombi','involved.moreEyebrow':'Njia Nyingine za Kushiriki','involved.moreTitle':'Chagua njia inayokufaa','involved.more1':'Changia au weka ahadi ya kusaidia kazi yetu moja kwa moja.','involved.more2':'Shirikiana nasi kama taasisi, kanisa, biashara, au mdhamini.','involved.more3':'Muda na ujuzi wako huleta mabadiliko ya kudumu katika jamii yetu.','involved.partnerEyebrow':'Ushirikiano','involved.partnerTitle':'Ombi la ushirikiano / udhamini','involved.orgName':'Jina la taasisi / mtu binafsi *','involved.contactPerson':'Mtu wa mawasiliano','involved.partnerType':'Aina ya ushirikiano','involved.partnerSubmit':'Tuma Ombi',
      'partner.eyebrow':'Jenga Nasi','partner.pageTitle':'Tulete mabadiliko ya kudumu pamoja.','partner.pageLead':'Tunakaribisha ushirikiano, udhamini, uanachama, na ushirikiano wa kampeni kutoka taasisi, makanisa, biashara, na watu binafsi wanaoshiriki dhamira yetu.','partner.infoEyebrow':'Njia za Kushirikiana','partner.infoTitle':'Jinsi tunavyofanya kazi pamoja','partner.way1':'Ushirikiano wa taasisi na makanisa katika programu na huduma za jamii','partner.way2':'Udhamini wa mtoto, shughuli, au mradi wa jamii','partner.way3':'Uanachama na ushirikiano wa kampeni','partner.way4':'Msaada wa vifaa, utaalamu, au rasilimali za pamoja','partner.noteTitle':'Jinsi inavyofanya kazi:','partner.noteText':' Tuma ombi hili na timu yetu itakagua na kuwasiliana nawe kujadili hatua zinazofuata. Maombi ya ushirikiano hupitiwa na msimamizi; hakuna ahadi inayoundwa kiotomatiki.','partner.otherTitle':'Unatafuta njia nyingine ya kusaidia?','partner.formEyebrow':'Fomu ya Ombi la Ushirikiano',
      'leadership.crumb':'Uongozi','leadership.eyebrow':'Uongozi na Timu','leadership.title':'Watu walio nyuma ya dhamira.','leadership.lead':'Uongozi wetu umejitolea kuhudumia kwa uadilifu, huruma, na uwajibikaji.','leadership.noteTitle':'Kumbuka:','leadership.noteText':' Wasifu wa uongozi unaoonyeshwa hapa umechapishwa na taasisi. Kwa maswali rasmi, tafadhali wasiliana nasi moja kwa moja.',
      'store.eyebrow':'Duka la Usaidizi','store.title':'Nunua ili kuunga mkono dhamira.','store.lead':'Kila ununuzi husaidia kufadhili programu zetu na huduma za jamii. Weka oda na timu yetu itawasiliana nawe kuthibitisha malipo na uwasilishaji.','store.orderEyebrow':'Weka Oda','store.orderTitle':'Maelezo ya oda yako','store.paymentNote':'Malipo yanathibitishwa na timu yetu baada ya kuweka oda. Tutawasiliana nawe na maelekezo ya malipo.','store.placeOrder':'Weka Oda',
      'contact.eyebrow':'WASILIANA NASI','contact.title':'Tuko hapa kukusaidia kuhudumia kwa huruma.','contact.lead':'Una swali, unataka kushirikiana, kujitolea, au kuunga mkono kazi yetu Mbeya? Wasiliana nasi na timu yetu itakujibu kwa upendo.','contact.details':'Maelezo ya mawasiliano','contact.detailsEyebrow':'Maelezo ya mawasiliano','contact.phoneLabel':'Tupigie Simu','contact.phoneNote':'Zungumza na timu yetu kuhusu msaada, ushirikiano, au programu.','contact.emailLabel':'Tutumie Barua Pepe','contact.emailNote':'Tuma swali lako au tuambie ungependa kusaidia vipi.','contact.locationLabel':'Ofisi / Mahali Petu','contact.hoursLabel':'Muda wa Majibu','contact.hoursValue':'Jumatatu – Jumamosi','contact.hoursNote':'Tunalenga kujibu haraka iwezekanavyo.','contact.sendMessage':'Tutumie ujumbe','contact.formEyebrow':'Tutumie Ujumbe','contact.formLead':'Jaza fomu na timu yetu itakujibu hivi karibuni.','contact.privacyNote':'Tunashughulikia taarifa zako kwa uangalifu na kuzitumia tu kujibu ombi lako.','contact.subject':'Mada','contact.send':'Tuma Ujumbe','contact.trust1':'Msaada wa Kirafiki','contact.trust2':'Majibu ya Haraka','contact.trust3':'Salama na Siri','contact.trust4':'Tunalenga Jamii','contact.subjectGeneral':'Swali la Jumla','contact.subjectDonation':'Msaada wa Mchango','contact.subjectVolunteer':'Kujitolea','contact.subjectPartnership':'Ushirikiano / Udhamini','contact.subjectProgram':'Msaada wa Programu','contact.subjectOther':'Nyingine','contact.faqEyebrow':'Kabla Hujawasiliana','contact.faqTitle':'Majibu ya haraka kwa maswali ya kawaida.','contact.faq1q':'Mtajibu haraka kiasi gani?','contact.faq1a':'Tunalenga kujibu haraka iwezekanavyo. Muda unaweza kutofautiana kulingana na ujumbe na shughuli za uwandani.','contact.faq2q':'Naweza kutembelea au kushirikiana na taasisi?','contact.faq2a':'Ndiyo. Wasiliana nasi kujadili ushirikiano, kujitolea, ziara, au msaada wa programu, na tutakuongoza hatua zinazofuata.','contact.faq3q':'Nawezaje kuunga mkono kazi yenu?','contact.faq3a':'Unaweza kuchangia, kujitolea, kushirikiana nasi, au kuunga mkono programu maalum. Tumia fomu na uchague mada inayofaa.','contact.faq4q':'Je, mnathibitisha michango kiotomatiki?','contact.faq4a':'Hapana. Michango hupitiwa na kuthibitishwa kwa mkono na timu yetu kwa uwajibikaji na uwazi.',
      'footer.tagline':'Taasisi ya kibinadamu Mbeya, Tanzania, inayohudumia jamii zilizo hatarini kwa upendo, utu, na uwajibikaji.','footer.quickLinks':'Viungo vya Haraka','footer.getInvolved':'Shiriki','footer.contact':'Mawasiliano','footer.rights':'Haki zote zimehifadhiwa.','footer.privacy':'Sera ya Faragha','footer.terms':'Masharti','footer.safeguarding':'Ulinzi wa Mtoto',
      'filters.allStatuses':'Hali zote','filters.ongoing':'Inaendelea','filters.completed':'Imekamilika','filters.planned':'Imepangwa','filters.allCategories':'Makundi yote',
      'about.eyebrow':'Kuhusu Taasisi','about.title':'Imekita mizizi katika huruma. Inaendeshwa na kusudi.','about.lead':'Caring Heart Vision Foundation ni taasisi isiyo ya kibiashara ya kibinadamu iliyoko Mbeya, Tanzania, iliyojitolea kuwahudumia watu walio hatarini kwa utu, upendo, na uwajibikaji.','about.storyEyebrow':'Hadithi Yetu','about.storyTitle':'Dira iliyozaliwa moyoni.','about.storyP1':'Caring Heart Vision Foundation ilianzishwa tarehe <strong>26 Desemba 2025</strong> Mbeya, Tanzania. Ilianzishwa kwa imani rahisi lakini yenye nguvu: kwamba kila mtu anastahili kuonekana, kuthaminiwa, na kusaidiwa.','about.storyP2':'Kutoka kwa watoto yatima hadi watu wenye ulemavu, kutoka familia zilizo katika ugumu hadi jamii zinazohitaji, tupo kuweka mkono wa huruma na moyo wa matumaini. Kazi yetu imejikita katika mahitaji halisi ya jamii na inaongozwa na huruma, uadilifu, na umoja.','about.storyP3':'Tunakua hatua kwa hatua — kujenga programu, kuunda ushirikiano, na kujenga msingi wa uaminifu utakaohudumia vizazi vijavyo.','about.visionTitle':'Dira Yetu','about.visionText':'Jamii yenye huruma ambapo kila mtu aliye hatarini — watoto, watu wenye ulemavu, na familia zinazohitaji — anaishi kwa utu, matumaini, na fursa.','about.missionTitle':'Dhamira Yetu','about.missionText':'Kuhudumia jamii zilizo hatarini Mbeya na kwingineko kupitia programu za huruma, msaada wa vitendo, na ushirikiano unaorejesha matumaini na kubadilisha maisha.','about.valuesEyebrow':'Maadili Yetu','about.valuesTitle':'Moyo ulio nyuma ya kila tunachofanya','about.v1':'Tunaongoza kwa upendo na kumtendea kila mtu kwa huduma ya kweli.','about.v2':'Tunaheshimu thamani ya kila binadamu tunayemhudumia.','about.v3':'Tunasimamia rasilimali kwa uwajibikaji na kutenda kwa uwazi.','about.v4':'Tunaamini mabadiliko ya kudumu hutokea tunapofanya kazi pamoja.','about.objEyebrow':'Malengo Yetu','about.objTitle':'Tunacholenga kufanikisha','about.obj1':'Kusaidia watoto yatima na walio hatarini kwa huduma, ulinzi, na upatikanaji wa elimu.','about.obj2':'Kukuza ushirikishwaji na msaada wa vitendo kwa watu wenye ulemavu.','about.obj3':'Kutoa msaada wa kibinadamu kwa familia na jamii zinazokabiliwa na ugumu.','about.obj4':'Kufanya huduma za jamii na gerezani zinazorejesha utu na matumaini.','about.obj5':'Kujenga ushirikiano unaoimarisha athari endelevu ya jamii.','about.obj6':'Kufanya kazi kwa uwazi, uwajibikaji, na ulinzi kuwa mstari wa mbele.','about.areasTitle':'Maeneo ya Kuingilia','about.areasLead':'Kazi yetu inalenga mahitaji makubwa zaidi katika jamii yetu.',
      'area.children':'Watoto na Vijana','area.childrenv':'Huduma na Elimu','area.disability':'Ujumuishi wa Ulemavu','area.disabilityv':'Msaada na Utu','area.prison':'Huduma ya Gerezani','area.prisonv':'Matumaini na Utu','area.community':'Huduma ya Jamii','area.communityv':'Msaada na Uwezeshaji','area.humanitarian':'Msaada wa Kibinadamu','area.humanitarianv':'Msaada wa Vitendo'
    }
  };
  function t(key){ return (T[state.lang] && T[state.lang][key]) || T.en[key] || key; }
  function applyLang(){
    document.documentElement.lang = state.lang;
    $$('[data-i18n]').forEach(el => {
      const k = el.getAttribute('data-i18n');
      const val = t(k);
      if (val.includes('<')) el.innerHTML = val; else el.textContent = val;
    });
    $$('.lang-btn').forEach(b => b.classList.toggle('active', b.dataset.lang === state.lang));
  }
  function setLang(lang){ state.lang = lang; localStorage.setItem('chvf_lang', lang); applyLang(); renderAll(); }
  $$('.lang-btn').forEach(b => b.addEventListener('click', () => setLang(b.dataset.lang)));

  // Routing
  const pages = ['home','about','programs','program-detail','projects','donate','partnership','get-involved','impact','leadership','events','news','store','contact'];
  function showPage(name){
    pages.forEach(p => { const el = $('#page-'+p); if (el) el.classList.toggle('hidden', p !== name); });
    $$('.main-nav a[data-route]:not(.btn)').forEach(a => a.classList.toggle('active', a.dataset.route === name));
    window.scrollTo({top:0, behavior:'smooth'});
    const nav = $('#mainNav'); if (nav) nav.classList.remove('open');
    const mb = $('#menuBtn'); if (mb) mb.setAttribute('aria-expanded','false');
  }
  function route(){
    const hash = (location.hash || '#home').replace('#','');
    const [name, param] = hash.split('/');
    if (name === 'program' && param) { showProgramDetail(param); return; }
    if (pages.includes(name)) { showPage(name); if(name==='projects') loadProjects(); if(name==='events') loadEvents(); }
    else showPage('home');
  }
  window.addEventListener('hashchange', route);
  document.addEventListener('click', (e) => {
    const a = e.target.closest('[data-route]');
    if (!a) return;
    const r = a.getAttribute('data-route');
    if (!r) return;
    e.preventDefault();
    location.hash = '#' + r;
    route();
  });
  const menuBtn = $('#menuBtn');
  if (menuBtn) menuBtn.addEventListener('click', () => { const open = $('#mainNav').classList.toggle('open'); menuBtn.setAttribute('aria-expanded', open?'true':'false'); });

  // Helpers
  const esc = (s) => String(s??'').replace(/[&<>"']/g, m => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[m]));
  const pick = (obj, en, sw) => { const v = state.lang === 'sw' ? (obj[sw] || obj[en]) : (obj[en] || obj[sw]); return v || ''; };
  async function api(path, opts={}){
    const res = await fetch(path, {headers:{'Content-Type':'application/json', ...(opts.headers||{})}, ...opts});
    const data = await res.json().catch(()=>({}));
    if(!res.ok || data.ok === false) throw new Error(data.message || 'Request failed');
    return data;
  }
  function fmtDate(s){ if(!s) return ''; const d = new Date(s); if(isNaN(d)) return s; return d.toLocaleDateString(state.lang==='sw'?'sw-TZ':'en-GB',{day:'numeric',month:'long',year:'numeric'}); }
  function money(n, cur='TZS'){ const num = Number(n||0); return cur + ' ' + num.toLocaleString('en-US'); }

  function empty(msg){ return `<div class="empty-state">${esc(msg)}</div>`; }

  // Renderers
  function renderPrograms(){
    const items = state.programs.slice(0,6);
    const html = items.map(p => `
      <article class="card">
        <img class="card-img" src="${esc(p.image_url || 'https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(p,'title_en','title_sw'))}" loading="lazy">
        <div class="card-body">
          <span class="tag">${state.lang==='sw'?'Programu':'Program'}</span>
          <h3>${esc(pick(p,'title_en','title_sw'))}</h3>
          <p>${esc(pick(p,'summary_en','summary_sw'))}</p>
          <a class="card-link" href="#program/${encodeURIComponent(p.slug)}" data-program="${esc(p.slug)}">${state.lang==='sw'?'Jifunze zaidi':'Learn more'} &rarr;</a>
        </div>
      </article>`).join('');
    $('#homePrograms').innerHTML = html || empty(state.lang==='sw'?'Programu zitaongezwa hivi karibuni.':'Programs will be added soon.');
    $('#programsList').innerHTML = state.programs.map(p => `
      <article class="card">
        <img class="card-img" src="${esc(p.image_url || 'https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(p,'title_en','title_sw'))}" loading="lazy">
        <div class="card-body">
          <span class="tag">${state.lang==='sw'?'Programu':'Program'}</span>
          <h3>${esc(pick(p,'title_en','title_sw'))}</h3>
          <p>${esc(pick(p,'summary_en','summary_sw'))}</p>
          <a class="card-link" href="#program/${encodeURIComponent(p.slug)}">${state.lang==='sw'?'Fungua programu':'Open program'} &rarr;</a>
        </div>
      </article>`).join('') || empty(state.lang==='sw'?'Hakuna programu kwa sasa.':'No programs available yet.');
    $$('#programsList [data-program], #homePrograms [data-program]').forEach(a=>a.addEventListener('click', (e)=>{e.preventDefault(); location.hash = '#program/'+a.dataset.program;}));
  }

  async function showProgramDetail(slug){
    try {
      const res = await api('/api/programs/' + encodeURIComponent(slug));
      const p = res.data;
      $('#programDetailCrumb').textContent = pick(p,'title_en','title_sw');
      $('#programDetailTitle').textContent = pick(p,'title_en','title_sw');
      $('#programDetailSummary').textContent = pick(p,'summary_en','summary_sw');
      $('#programDetailImage').src = p.image_url || 'https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?auto=format&fit=crop&w=1200&q=80';
      $('#programDetailImage').alt = pick(p,'title_en','title_sw');
      $('#programDetailDesc').textContent = pick(p,'description_en','description_sw') || pick(p,'summary_en','summary_sw');
      $('#programDetailObjectives').textContent = pick(p,'objectives_en','objectives_sw') || (state.lang==='sw'?'Maelezo yataongezwa hivi karibuni.':'Details will be published soon.');
      $('#programDetailTarget').textContent = pick(p,'target_en','target_sw') || (state.lang==='sw'?'Jamii na watu walio hatarini.':'Vulnerable individuals and communities.');
      $('#programDetailActivities').textContent = pick(p,'activities_en','activities_sw') || (state.lang==='sw'?'Shughuli zitaongezwa hivi karibuni.':'Activities will be published soon.');
      showPage('program-detail');
    } catch(e) { location.hash = '#programs'; }
  }

  function projectCard(p){
    const status = p.status || 'planned';
    const label = {ongoing: state.lang==='sw'?'Inaendelea':'Ongoing', completed: state.lang==='sw'?'Imekamilika':'Completed', planned: state.lang==='sw'?'Imepangwa':'Planned'}[status] || status;
    return `<article class="card">
      <img class="card-img" src="${esc(p.image_url || 'https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(p,'title_en','title_sw'))}" loading="lazy">
      <div class="card-body">
        <div class="meta"><span class="pill">${esc(label)}</span><span>${esc(p.location || 'Mbeya, Tanzania')}</span></div>
        <h3>${esc(pick(p,'title_en','title_sw'))}</h3>
        <p>${esc(pick(p,'summary_en','summary_sw') || pick(p,'description_en','description_sw').slice(0,140))}</p>
        ${p.budget_public && p.budget_amount ? `<div class="meta"><strong>${state.lang==='sw'?'Bajeti':'Budget'}:</strong> ${esc(money(p.budget_amount, p.budget_currency||'TZS'))}</div>` : ''}
      </div>
    </article>`;
  }

  function renderHomeProjects(){
    const items = state.projects.slice(0,3);
    $('#homeProjects').innerHTML = items.map(projectCard).join('') || empty(state.lang==='sw'?'Miradi itaonekana hapa mara itakapochapishwa.':'Projects will appear here once published.');
  }
  async function loadProjects(){
    const status = $('#projectStatusFilter').value;
    const category = $('#projectCategoryFilter').value;
    const qs = new URLSearchParams(); if(status) qs.set('status', status); if(category) qs.set('category', category);
    const res = await api('/api/projects' + (qs.toString() ? '?'+qs.toString() : ''));
    const items = res.data || [];
    $('#projectsList').innerHTML = items.map(projectCard).join('') || empty(state.lang==='sw'?'Hakuna miradi iliyopatikana kwa kichujio hiki.':'No projects found for this filter.');
  }
  $('#projectStatusFilter').addEventListener('change', loadProjects);
  $('#projectCategoryFilter').addEventListener('change', loadProjects);

  function renderStats(){
    const items = state.impact;
    const html = items.map(s => `
      <div class="stat-item">
        <span class="stat-num">${esc(String(s.value))}${esc(s.suffix||'')}</span>
        <div class="stat-label">${esc(pick(s,'label_en','label_sw'))}</div>
        <div class="stat-meta">${esc(s.period || '')}${s.source ? ' • '+esc(s.source) : ''}</div>
      </div>`).join('');
    $('#homeStats').innerHTML = html || empty(state.lang==='sw'?'Takwimu zitachapishwa hivi karibuni.':'Impact stats will be published soon.');
    $('#impactStats').innerHTML = items.map(s => `
      <div class="stat-card" style="text-align:center">
        <div class="v" style="font-size:2.2rem">${esc(String(s.value))}${esc(s.suffix||'')}</div>
        <div class="k" style="margin-top:8px">${esc(pick(s,'label_en','label_sw'))}</div>
        <div style="margin-top:8px;font-family:system-ui,sans-serif;font-size:.72rem;color:#777">${esc(s.period||'')} ${s.source?'<br>Source: '+esc(s.source):''}</div>
      </div>`).join('') || empty(state.lang==='sw'?'Hakuna takwimu za umma bado.':'No public stats yet.');
  }

  function renderNews(){
    const items = state.news.slice(0,3);
    $('#homeNews').innerHTML = items.map(n => newsCard(n)).join('') || empty(state.lang==='sw'?'Habari zitaonekana hapa hivi karibuni.':'News updates will appear here soon.');
    $('#newsList').innerHTML = state.news.map(n => newsCard(n)).join('') || empty(state.lang==='sw'?'Hakuna habari bado.':'No news yet.');
  }
  function newsCard(n){
    return `<article class="card news-card">
      <img class="card-img" src="${esc(n.image_url || 'https://images.unsplash.com/photo-1529390079861-591de354faf5?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(n,'title_en','title_sw'))}" loading="lazy">
      <div class="card-body">
        <div class="meta"><span>${esc(fmtDate(n.published_at || n.created_at))}</span><span>${esc(n.category||'News')}</span></div>
        <h3>${esc(pick(n,'title_en','title_sw'))}</h3>
        <p>${esc(pick(n,'summary_en','summary_sw') || pick(n,'body_en','body_sw').slice(0,140))}</p>
      </div>
    </article>`;
  }
  function renderStories(){
    $('#storiesList').innerHTML = state.stories.map(s => `
      <article class="card">
        ${s.image_url ? `<img class="card-img" src="${esc(s.image_url)}" alt="${esc(pick(s,'title_en','title_sw'))}" loading="lazy">` : ''}
        <div class="card-body">
          <span class="tag">${state.lang==='sw'?'Hadithi':'Story'}</span>
          <h3>${esc(pick(s,'title_en','title_sw'))}</h3>
          <p>${esc(pick(s,'body_en','body_sw').slice(0,180))}</p>
        </div>
      </article>`).join('') || empty(state.lang==='sw'?'Hadithi zitachapishwa baada ya ukaguzi wa ridhaa na ulinzi.':'Stories will be published after consent and safeguarding review.');
  }

  function eventCard(e){
    const label = {upcoming:state.lang==='sw'?'Inakuja':'Upcoming',ongoing:state.lang==='sw'?'Inaendelea':'Ongoing',completed:state.lang==='sw'?'Imekamilika':'Completed',cancelled:state.lang==='sw'?'Imesitishwa':'Cancelled'}[e.status]||e.status;
    return `<article class="card">
      <img class="card-img" src="${esc(e.image_url || 'https://images.unsplash.com/photo-1511632765486-a01980e01a18?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(e,'title_en','title_sw'))}" loading="lazy">
      <div class="card-body">
        <div class="meta"><span class="pill">${esc(label)}</span><span>${esc(fmtDate(e.event_date))}</span></div>
        <h3>${esc(pick(e,'title_en','title_sw'))}</h3>
        <p>${esc(pick(e,'description_en','description_sw').slice(0,150))}</p>
        <div class="meta"><span>${esc(e.location||'Mbeya, Tanzania')}</span></div>
        ${e.status==='upcoming' ? `<button class="btn btn-outline btn-sm mt-16" onclick="window.CHVF.openEventRegister(${e.id}, '${esc(pick(e,'title_en','title_sw')).replace(/'/g,"&#39;")}')">${state.lang==='sw'?'Jisajili':'Register'}</button>` : ''}
      </div>
    </article>`;
  }
  function renderHomeEvents(){
    $('#homeEvents').innerHTML = state.events.slice(0,3).map(eventCard).join('') || empty(state.lang==='sw'?'Matukio yataonekana hapa.':'Events will appear here.');
  }
  async function loadEvents(){
    const status = $('#eventStatusFilter').value;
    const res = await api('/api/events' + (status ? '?status='+encodeURIComponent(status) : ''));
    state.eventsAll = res.data || [];
    $('#eventsList').innerHTML = state.eventsAll.map(eventCard).join('') || empty(state.lang==='sw'?'Hakuna matukio kwa sasa.':'No events found.');
  }
  $('#eventStatusFilter').addEventListener('change', loadEvents);

  function renderLeadership(){
    $('#leadershipList').innerHTML = state.leadership.map(l => `
      <article class="card">
        <img class="card-img" src="${esc(l.image_url || 'https://images.unsplash.com/photo-1522075469751-3a6694fb2f61?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(l.full_name)}" loading="lazy" style="height:320px;object-position:top">
        <div class="card-body">
          <span class="tag">${esc(pick(l,'position_en','position_sw'))}</span>
          <h3>${esc(l.full_name)}</h3>
          <p>${esc(pick(l,'bio_en','bio_sw') || pick(l,'responsibilities_en','responsibilities_sw'))}</p>
        </div>
      </article>`).join('') || empty(state.lang==='sw'?'Wasifu wa uongozi utachapishwa hapa na taasisi.':'Leadership profiles will be published here by the foundation.');
  }

  function renderProducts(){
    $('#productsList').innerHTML = state.products.map(p => `
      <article class="card product-card">
        <img class="card-img" src="${esc(p.image_url || 'https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?auto=format&fit=crop&w=1200&q=80')}" alt="${esc(pick(p,'name_en','name_sw'))}" loading="lazy">
        <div class="card-body">
          <span class="tag">${esc(p.category||'Product')}</span>
          <h3>${esc(pick(p,'name_en','name_sw'))}</h3>
          <p>${esc(pick(p,'description_en','description_sw'))}</p>
          <div class="price">${esc(money(p.price, p.currency||'TZS'))}</div>
          <div class="qty-row">
            <button type="button" onclick="window.CHVF.changeQty(${p.id},-1)">-</button>
            <input id="qty-${p.id}" type="number" min="0" value="${state.cart[p.id]||0}" onchange="window.CHVF.setQty(${p.id}, this.value)">
            <button type="button" onclick="window.CHVF.changeQty(${p.id},1)">+</button>
          </div>
          <div style="font-family:system-ui,sans-serif;font-size:.78rem;color:${p.availability==='in_stock'?'#1f6a3a':'#a12a2a'}">${p.availability==='in_stock'?(state.lang==='sw'?'Inapatikana':'In stock'):(state.lang==='sw'?'Haipatikani':'Out of stock')}</div>
        </div>
      </article>`).join('') || empty(state.lang==='sw'?'Bidhaa hazijapatikana kwa sasa.':'No products available right now.');
    renderCart();
  }
  function renderCart(){
    const lines = Object.entries(state.cart).filter(([,q])=>q>0).map(([id,q]) => {
      const p = state.products.find(x=>String(x.id)===String(id)); if(!p) return null; return {name: pick(p,'name_en','name_sw'), qty:q, price:p.price, currency:p.currency||'TZS', line:p.price*q};
    }).filter(Boolean);
    if(lines.length===0){ $('#cartSummary').innerHTML = `<span style="color:#777">${state.lang==='sw'?'Hakuna bidhaa iliyochaguliwa.':'No items selected yet.'}</span>`; return; }
    const total = lines.reduce((a,b)=>a+b.line,0);
    $('#cartSummary').innerHTML = `<div style="border:1px solid #eee;border-radius:10px;padding:14px;background:#fcfafa">
      ${lines.map(l=>`<div style="display:flex;justify-content:space-between;padding:6px 0;border-bottom:1px dashed #eee"><span>${esc(l.name)} x ${l.qty}</span><strong>${esc(money(l.line,l.currency))}</strong></div>`).join('')}
      <div style="display:flex;justify-content:space-between;padding-top:10px;font-weight:800"><span>${state.lang==='sw'?'Jumla':'Total'}</span><span>${esc(money(total,'TZS'))}</span></div>
    </div>`;
  }

  function renderReports(){
    $('#reportsList').innerHTML = state.reports.length ? state.reports.map(r => `
      <div class="donate-detail" style="align-items:flex-start;gap:16px">
        <div>
          <strong style="display:block;font-family:system-ui,sans-serif">${esc(pick(r,'title_en','title_sw'))}</strong>
          <span class="k">${esc(r.category||'Report')} ${r.period? ' • '+esc(r.period):''}</span>
        </div>
        ${r.file_url ? `<a class="card-link" href="${esc(r.file_url)}" target="_blank" rel="noopener">${state.lang==='sw'?'Fungua':'Open'} &rarr;</a>` : `<span class="k">${state.lang==='sw'?'Inasubiri chapisho':'Pending publication'}</span>`}
      </div>`).join('') : `<p style="color:#666;font-family:system-ui,sans-serif">${state.lang==='sw'?'Ripoti zitachapishwa hapa zinapopatikana.':'Reports will be published here as they become available.'}</p>`;
  }

  function renderAll(){ renderPrograms(); renderHomeProjects(); renderStats(); renderNews(); renderStories(); renderHomeEvents(); renderLeadership(); renderProducts(); renderReports(); applySettings(); }

  // Settings
  function applySettings(){
    const s = state.settings || {};
    const setText = (id, val) => { const el = document.getElementById(id); if(el && val) el.textContent = val; };
    const setHref = (id, val) => { const el = document.getElementById(id); if(el && val) el.href = val; };
    setText('donationNumberDisplay', s.donation_number || '351954500');
    setText('donationNameDisplay', s.donation_name || 'Caring Heart Vision');
    setText('contactPhone', s.phone); setText('contactWhatsapp', s.whatsapp); setText('contactEmail', s.email); setText('contactLocation', s.location);
    setText('footerLocation', s.location); setText('footerPhone', s.phone); setText('footerEmail', s.email);
    const wa = s.whatsapp ? 'https://wa.me/' + String(s.whatsapp).replace(/[^0-9]/g,'') : null;
    if (wa) { /* could link */ }
    setHref('socialFacebook', s.facebook || '#'); setHref('socialInstagram', s.instagram || '#'); setHref('socialTiktok', s.tiktok || '#'); setHref('socialYoutube', s.youtube || '#');
    setHref('fFacebook', s.facebook || '#'); setHref('fInstagram', s.instagram || '#'); setHref('fTiktok', s.tiktok || '#'); setHref('fYoutube', s.youtube || '#');
    if (s.map_embed) { const m = document.getElementById('mapFrame'); if(m) m.src = s.map_embed; }
  }

  // Forms
  function bindForm(formId, msgId, handler){
    const form = document.getElementById(formId); if(!form) return;
    form.addEventListener('submit', async (e) => {
      e.preventDefault();
      const msg = document.getElementById(msgId);
      msg.className = 'form-msg show'; msg.textContent = state.lang==='sw'?'Inatuma...':'Sending...';
      try {
        const data = await handler();
        msg.className = 'form-msg show ok'; msg.textContent = data.message || (state.lang==='sw'?'Imepokelewa.':'Received.');
        form.reset();
      } catch(err) {
        msg.className = 'form-msg show err'; msg.textContent = err.message || (state.lang==='sw'?'Hitilafu imetokea.':'Something went wrong.');
      }
    });
  }

  bindForm('newsletterForm','newsletterMsg', async () => (await api('/api/newsletter',{method:'POST', body: JSON.stringify({name:$('#nlName').value, email:$('#nlEmail').value})})).data);
  bindForm('contactForm','contactMsg', async () => (await api('/api/contact',{method:'POST', body: JSON.stringify({full_name:$('#cName').value,email:$('#cEmail').value,phone:$('#cPhone').value,subject:$('#cSubject').value,message:$('#cMessage').value})})).data);
  bindForm('donationForm','donationMsg', async () => (await api('/api/donations',{method:'POST', body: JSON.stringify({donor_name:$('#donName').value,email:$('#donEmail').value,donor_phone:$('#donPhone').value,donor_email:$('#donEmail').value,kind:$('#donKind').value,amount:$('#donAmount').value,method:$('#donMethod').value,message:$('#donMessage').value,evidence_note:$('#donEvidence').value,currency:'TZS'})})).data);
  bindForm('volunteerForm','volunteerMsg', async () => {
    if(!$('#volConsent').checked) throw new Error(state.lang==='sw'?'Tafadhali kubali kuwasiliana nawe.':'Please confirm consent to be contacted.');
    return (await api('/api/volunteers',{method:'POST', body: JSON.stringify({full_name:$('#volName').value,email:$('#volEmail').value,phone:$('#volPhone').value,location:$('#volLocation').value,interests:$('#volInterests').value,skills:$('#volSkills').value,availability:$('#volAvail').value,motivation:$('#volMotivation').value,consent:$('#volConsent').checked})})).data;
  });
  bindForm('partnerForm','partnerMsg', async () => {
    if(!$('#parConsent').checked) throw new Error(state.lang==='sw'?'Tafadhali kubali kuwasiliana nawe.':'Please confirm consent to be contacted.');
    return (await api('/api/partnerships',{method:'POST', body: JSON.stringify({organization_name:$('#parOrg').value,contact_person:$('#parPerson').value,email:$('#parEmail').value,phone:$('#parPhone').value,partnership_type:$('#parType').value,message:$('#parMessage').value,consent:$('#parConsent').checked})})).data;
  });
  bindForm('orderForm','orderMsg', async () => {
    const items = Object.entries(state.cart).filter(([,q])=>q>0).map(([id,q])=>({product_id:Number(id), quantity:Number(q)}));
    if(items.length===0) throw new Error(state.lang==='sw'?'Tafadhali chagua angalau bidhaa moja.':'Please select at least one product.');
    const res = (await api('/api/orders',{method:'POST', body: JSON.stringify({customer_name:$('#ordName').value,customer_email:$('#ordEmail').value,customer_phone:$('#ordPhone').value,customer_location:$('#ordLocation').value,note:$('#ordNote').value,items})})).data;
    state.cart = {}; renderProducts();
    return res;
  });

  // Store cart helpers
  window.CHVF = {
    changeQty(id, delta){ const cur = Number(state.cart[id]||0); const next = Math.max(0, cur + delta); state.cart[id]=next; const inp = document.getElementById('qty-'+id); if(inp) inp.value = next; renderCart(); },
    setQty(id, val){ state.cart[id] = Math.max(0, Number(val||0)); renderCart(); },
    openEventRegister(id, title){
      const name = prompt((state.lang==='sw'?'Jina kamili kwa ajili ya usajili: ':'Full name for registration: ') + title);
      if(!name) return;
      const contact = prompt(state.lang==='sw'?'Email au namba ya simu:':'Email or phone number:') || '';
      api('/api/events/'+id+'/register',{method:'POST', body: JSON.stringify({full_name:name, email:contact.includes('@')?contact:'', phone:contact.includes('@')?'':contact})})
        .then(r=>alert(r.data.message||'Registered')).catch(e=>alert(e.message));
    }
  };

  // Policies
  const policies = {
    privacy: { title: {en:'Privacy Policy', sw:'Sera ya Faragha'}, body: {en:`<p>Caring Heart Vision Foundation respects your privacy. We collect personal information you voluntarily submit (such as name, email, phone number, and message content) when you contact us, donate, volunteer, partner, register for events, or place orders.</p><p><strong>How we use information:</strong> to respond to inquiries, manage donations and applications, coordinate events and orders, improve our services, and maintain internal records.</p><p><strong>Data protection:</strong> we take reasonable administrative and technical measures to protect your information. We do not sell personal data.</p><p><strong>Sharing:</strong> information may be accessed by authorized foundation administrators for legitimate operational purposes only.</p><p><strong>Your rights:</strong> you may request access, correction, or deletion of your personal information by contacting us at the official foundation contact details.</p><p><strong>Children's data:</strong> we apply special care to children's information and do not publish sensitive child-identifying details without documented consent and safeguarding review.</p>`,
      sw:`<p>Caring Heart Vision Foundation inaheshimu faragha yako. Tunakusanya taarifa binafsi unazowasilisha kwa hiari (kama jina, barua pepe, namba ya simu, na maudhui ya ujumbe) unapowasiliana nasi, kuchangia, kujitolea, kushirikiana, kujisajili kwa matukio, au kuweka oda.</p><p><strong>Jinsi tunavyotumia taarifa:</strong> kujibu maombi, kusimamia michango na maombi, kuratibu matukio na oda, kuboresha huduma zetu, na kutunza kumbukumbu za ndani.</p><p><strong>Ulinzi wa data:</strong> tunachukua hatua zinazofaa za kiutawala na kiufundi kulinda taarifa zako. Hatuuzi data binafsi.</p><p><strong>Haki zako:</strong> unaweza kuomba kupata, kusahihisha, au kufuta taarifa zako binafsi kwa kuwasiliana nasi kupitia maelezo rasmi ya mawasiliano ya taasisi.</p>`}},
    terms: { title: {en:'Terms and Conditions', sw:'Masharti na Vigezo'}, body: {en:`<p>By using this website, you agree to use it lawfully and respectfully. Content on this site is for general information about Caring Heart Vision Foundation and its activities.</p><p><strong>Donations:</strong> donation submissions made through this website are pledges/inquiries unless explicitly confirmed by the foundation. Mobile money payments are not automatically verified by this website.</p><p><strong>Orders:</strong> store orders are requests. Payment and delivery are confirmed manually by the foundation.</p><p><strong>Accuracy:</strong> we strive to keep information accurate and updated, but some content may change.</p><p><strong>Contact:</strong> for questions about these terms, contact the foundation through official channels.</p>`,
      sw:`<p>Kwa kutumia tovuti hii, unakubali kuitumia kwa njia halali na kwa heshima. Maudhui ya tovuti hii ni kwa taarifa za jumla kuhusu Caring Heart Vision Foundation na shughuli zake.</p><p><strong>Michango:</strong> mawasilisho ya michango kupitia tovuti hii ni ahadi/maombi isipokuwa yathibitishwe wazi na taasisi. Malipo ya pesa ya simu hayathibitishwi kiotomatiki na tovuti hii.</p><p><strong>Oda:</strong> oda za dukani ni maombi. Malipo na uwasilishaji huthibitishwa na taasisi.</p>`}},
    safeguarding: { title: {en:'Child Safeguarding Policy', sw:'Sera ya Ulinzi wa Mtoto'}, body: {en:`<p>Caring Heart Vision Foundation is committed to protecting children and vulnerable people in all our programs and communications.</p><p><strong>Safeguarding principles:</strong> dignity, safety, informed consent, privacy, and zero tolerance for abuse or exploitation.</p><p><strong>Media and stories:</strong> we do not publish children's full names, private contact details, or sensitive personal information where inappropriate. Photos, videos, or stories involving children require documented consent and safeguarding review before publication.</p><p><strong>Reporting concerns:</strong> any safeguarding concern should be reported immediately to foundation leadership through official contact channels.</p><p><strong>Staff and volunteers:</strong> all representatives are expected to act in the best interest of children and vulnerable beneficiaries.</p>`,
      sw:`<p>Caring Heart Vision Foundation imejitolea kulinda watoto na watu walio hatarini katika programu na mawasiliano yetu yote.</p><p><strong>Kanuni za ulinzi:</strong> utu, usalama, ridhaa ya taarifa, faragha, na kutovumilia unyanyasaji au unyonyaji.</p><p><strong>Picha na hadithi:</strong> hatuchapishi majina kamili ya watoto, maelezo binafsi ya mawasiliano, au taarifa nyeti zisizofaa. Picha, video, au hadithi zinazohusisha watoto zinahitaji ridhaa iliyoandikwa na mapitio ya ulinzi kabla ya kuchapishwa.</p>`}}
  };
  function openPolicy(key){ const p = policies[key]; if(!p) return; $('#policyTitle').textContent = p.title[state.lang] || p.title.en; $('#policyBody').innerHTML = p.body[state.lang] || p.body.en; $('#policyModal').classList.add('show'); }
  $('#privacyLink').addEventListener('click', (e)=>{e.preventDefault(); openPolicy('privacy');});
  $('#termsLink').addEventListener('click', (e)=>{e.preventDefault(); openPolicy('terms');});
  $('#safeguardingLink').addEventListener('click', (e)=>{e.preventDefault(); openPolicy('safeguarding');});
  $('#policyClose').addEventListener('click', ()=>$('#policyModal').classList.remove('show'));
  $('#policyModal').addEventListener('click', (e)=>{ if(e.target.id==='policyModal') $('#policyModal').classList.remove('show'); });

  // Init
  async function loadAll(){
    try { const s = await api('/api/settings/public'); state.settings = s.data || {}; } catch(e){}
    try { const r = await api('/api/programs'); state.programs = r.data || []; } catch(e){}
    try { const r = await api('/api/projects'); state.projects = r.data || []; } catch(e){}
    try { const r = await api('/api/events'); state.events = r.data || []; } catch(e){}
    try { const r = await api('/api/news?limit=12'); state.news = r.data || []; } catch(e){}
    try { const r = await api('/api/stories'); state.stories = r.data || []; } catch(e){}
    try { const r = await api('/api/impact'); state.impact = r.data || []; } catch(e){}
    try { const r = await api('/api/leadership'); state.leadership = r.data || []; } catch(e){}
    try { const r = await api('/api/products'); state.products = r.data || []; } catch(e){}
    try { const r = await api('/api/reports'); state.reports = r.data || []; } catch(e){}
    renderAll();
  }

  document.getElementById('footerYear').textContent = new Date().getFullYear();
  applyLang();
  loadAll();
  route();
})();

