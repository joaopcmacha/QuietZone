namespace QuietZone
{
    /// <summary>
    /// The Application Identifiers (AI) of GS1, with names. The number of each member is the AI: <c>(Gs1Ai)10</c> is
    /// <see cref="BatchLot"/>. AIs that only differ in the number of decimal places, such as 3100 to 3105, are one member, written "310n".
    /// Every method that receives a member also accepts the AI as text.
    /// </summary>
    public enum Gs1Ai
    {
        /// <summary>(00) Serial Shipping Container Code (SSCC): identifies a logistic unit, such as a pallet.</summary>
        Sscc = 0,

        /// <summary>(01) Global Trade Item Number (GTIN): identifies a product.</summary>
        Gtin = 1,

        /// <summary>(02) GTIN of the products contained in a logistic unit. Used with the count, AI 37.</summary>
        ContainedGtin = 2,

        /// <summary>(03) GTIN of a product made to order.</summary>
        MadeToOrderGtin = 3,

        /// <summary>(10) Batch or lot number.</summary>
        BatchLot = 10,

        /// <summary>(11) Production date.</summary>
        ProductionDate = 11,

        /// <summary>(12) Due date of the amount on a payment slip.</summary>
        DueDate = 12,

        /// <summary>(13) Packaging date.</summary>
        PackagingDate = 13,

        /// <summary>(15) Best before date.</summary>
        BestBeforeDate = 15,

        /// <summary>(16) Sell by date.</summary>
        SellByDate = 16,

        /// <summary>(17) Expiration date.</summary>
        ExpirationDate = 17,

        /// <summary>(20) Internal product variant.</summary>
        InternalProductVariant = 20,

        /// <summary>(21) Serial number.</summary>
        SerialNumber = 21,

        /// <summary>(22) Consumer product variant.</summary>
        ConsumerProductVariant = 22,

        /// <summary>(235) Serialised extension of the GTIN, controlled by a third party (TPX).</summary>
        ThirdPartySerialExtension = 235,

        /// <summary>(240) Additional product identification given by the manufacturer.</summary>
        AdditionalProductId = 240,

        /// <summary>(241) Part number of the customer.</summary>
        CustomerPartNumber = 241,

        /// <summary>(242) Variation number of a product made to order.</summary>
        MadeToOrderVariation = 242,

        /// <summary>(243) Packaging component number (PCN).</summary>
        PackagingComponentNumber = 243,

        /// <summary>(250) Secondary serial number.</summary>
        SecondarySerialNumber = 250,

        /// <summary>(251) Reference to the source entity.</summary>
        SourceEntityReference = 251,

        /// <summary>(253) Global Document Type Identifier (GDTI).</summary>
        DocumentTypeId = 253,

        /// <summary>(254) Extension component of a Global Location Number (GLN).</summary>
        LocationExtension = 254,

        /// <summary>(255) Global Coupon Number (GCN).</summary>
        CouponNumber = 255,

        /// <summary>(30) Number of items in a product of variable measure.</summary>
        VariableCount = 30,

        /// <summary>(310n) Net weight, in kilograms (product of variable measure).</summary>
        NetWeightKg = 310,

        /// <summary>(311n) Length or first dimension, in metres (product of variable measure).</summary>
        LengthMeters = 311,

        /// <summary>(312n) Width, diameter or second dimension, in metres (product of variable measure).</summary>
        WidthMeters = 312,

        /// <summary>(313n) Depth, thickness, height or third dimension, in metres (product of variable measure).</summary>
        HeightMeters = 313,

        /// <summary>(314n) Area, in square metres (product of variable measure).</summary>
        AreaSquareMeters = 314,

        /// <summary>(315n) Net volume, in litres (product of variable measure).</summary>
        NetVolumeLiters = 315,

        /// <summary>(316n) Net volume, in cubic metres (product of variable measure).</summary>
        NetVolumeCubicMeters = 316,

        /// <summary>(320n) Net weight, in pounds (product of variable measure).</summary>
        NetWeightPounds = 320,

        /// <summary>(321n) Length or first dimension, in inches (product of variable measure).</summary>
        LengthInches = 321,

        /// <summary>(322n) Length or first dimension, in feet (product of variable measure).</summary>
        LengthFeet = 322,

        /// <summary>(323n) Length or first dimension, in yards (product of variable measure).</summary>
        LengthYards = 323,

        /// <summary>(324n) Width, diameter or second dimension, in inches (product of variable measure).</summary>
        WidthInches = 324,

        /// <summary>(325n) Width, diameter or second dimension, in feet (product of variable measure).</summary>
        WidthFeet = 325,

        /// <summary>(326n) Width, diameter or second dimension, in yards (product of variable measure).</summary>
        WidthYards = 326,

        /// <summary>(327n) Depth, thickness, height or third dimension, in inches (product of variable measure).</summary>
        HeightInches = 327,

        /// <summary>(328n) Depth, thickness, height or third dimension, in feet (product of variable measure).</summary>
        HeightFeet = 328,

        /// <summary>(329n) Depth, thickness, height or third dimension, in yards (product of variable measure).</summary>
        HeightYards = 329,

        /// <summary>(330n) Logistic (gross) weight, in kilograms.</summary>
        GrossWeightKg = 330,

        /// <summary>(331n) Length or first dimension, in metres (logistic measure).</summary>
        LogisticLengthMeters = 331,

        /// <summary>(332n) Width, diameter or second dimension, in metres (logistic measure).</summary>
        LogisticWidthMeters = 332,

        /// <summary>(333n) Depth, thickness, height or third dimension, in metres (logistic measure).</summary>
        LogisticHeightMeters = 333,

        /// <summary>(334n) Area, in square metres (logistic measure).</summary>
        LogisticAreaSquareMeters = 334,

        /// <summary>(335n) Logistic volume, in litres.</summary>
        LogisticVolumeLiters = 335,

        /// <summary>(336n) Logistic volume, in cubic metres.</summary>
        LogisticVolumeCubicMeters = 336,

        /// <summary>(337n) Kilograms per square metre.</summary>
        KilogramsPerSquareMeter = 337,

        /// <summary>(340n) Logistic (gross) weight, in pounds.</summary>
        GrossWeightPounds = 340,

        /// <summary>(341n) Length or first dimension, in inches (logistic measure).</summary>
        LogisticLengthInches = 341,

        /// <summary>(342n) Length or first dimension, in feet (logistic measure).</summary>
        LogisticLengthFeet = 342,

        /// <summary>(343n) Length or first dimension, in yards (logistic measure).</summary>
        LogisticLengthYards = 343,

        /// <summary>(344n) Width, diameter or second dimension, in inches (logistic measure).</summary>
        LogisticWidthInches = 344,

        /// <summary>(345n) Width, diameter or second dimension, in feet (logistic measure).</summary>
        LogisticWidthFeet = 345,

        /// <summary>(346n) Width, diameter or second dimension, in yards (logistic measure).</summary>
        LogisticWidthYards = 346,

        /// <summary>(347n) Depth, thickness, height or third dimension, in inches (logistic measure).</summary>
        LogisticHeightInches = 347,

        /// <summary>(348n) Depth, thickness, height or third dimension, in feet (logistic measure).</summary>
        LogisticHeightFeet = 348,

        /// <summary>(349n) Depth, thickness, height or third dimension, in yards (logistic measure).</summary>
        LogisticHeightYards = 349,

        /// <summary>(350n) Area, in square inches (product of variable measure).</summary>
        AreaSquareInches = 350,

        /// <summary>(351n) Area, in square feet (product of variable measure).</summary>
        AreaSquareFeet = 351,

        /// <summary>(352n) Area, in square yards (product of variable measure).</summary>
        AreaSquareYards = 352,

        /// <summary>(353n) Area, in square inches (logistic measure).</summary>
        LogisticAreaSquareInches = 353,

        /// <summary>(354n) Area, in square feet (logistic measure).</summary>
        LogisticAreaSquareFeet = 354,

        /// <summary>(355n) Area, in square yards (logistic measure).</summary>
        LogisticAreaSquareYards = 355,

        /// <summary>(356n) Net weight, in troy ounces (product of variable measure).</summary>
        NetWeightTroyOunces = 356,

        /// <summary>(357n) Net weight or volume, in ounces (product of variable measure).</summary>
        NetWeightOrVolumeOunces = 357,

        /// <summary>(360n) Net volume, in US quarts (product of variable measure).</summary>
        NetVolumeQuarts = 360,

        /// <summary>(361n) Net volume, in US gallons (product of variable measure).</summary>
        NetVolumeGallons = 361,

        /// <summary>(362n) Logistic volume, in US quarts.</summary>
        LogisticVolumeQuarts = 362,

        /// <summary>(363n) Logistic volume, in US gallons.</summary>
        LogisticVolumeGallons = 363,

        /// <summary>(364n) Net volume, in cubic inches (product of variable measure).</summary>
        NetVolumeCubicInches = 364,

        /// <summary>(365n) Net volume, in cubic feet (product of variable measure).</summary>
        NetVolumeCubicFeet = 365,

        /// <summary>(366n) Net volume, in cubic yards (product of variable measure).</summary>
        NetVolumeCubicYards = 366,

        /// <summary>(367n) Logistic volume, in cubic inches.</summary>
        LogisticVolumeCubicInches = 367,

        /// <summary>(368n) Logistic volume, in cubic feet.</summary>
        LogisticVolumeCubicFeet = 368,

        /// <summary>(369n) Logistic volume, in cubic yards.</summary>
        LogisticVolumeCubicYards = 369,

        /// <summary>(37) Number of products, or of pieces of products, contained in a logistic unit.</summary>
        ContainedCount = 37,

        /// <summary>(390n) Amount payable, or value of a coupon, in the local currency.</summary>
        AmountPayable = 390,

        /// <summary>(391n) Amount payable, with the ISO currency code.</summary>
        AmountPayableWithCurrency = 391,

        /// <summary>(392n) Amount payable for a product of variable measure, in the local currency.</summary>
        Price = 392,

        /// <summary>(393n) Amount payable for a product of variable measure, with the ISO currency code.</summary>
        PriceWithCurrency = 393,

        /// <summary>(394n) Percentage discount of a coupon.</summary>
        CouponDiscountPercentage = 394,

        /// <summary>(395n) Amount payable per unit of measure, in the local currency (product of variable measure).</summary>
        PricePerUnitOfMeasure = 395,

        /// <summary>(400) Purchase order number of the customer.</summary>
        CustomerOrderNumber = 400,

        /// <summary>(401) Global Identification Number for Consignment (GINC).</summary>
        ConsignmentNumber = 401,

        /// <summary>(402) Global Shipment Identification Number (GSIN).</summary>
        ShipmentNumber = 402,

        /// <summary>(403) Routing code.</summary>
        RoutingCode = 403,

        /// <summary>(410) Global Location Number (GLN) of the place to deliver to.</summary>
        ShipToLocation = 410,

        /// <summary>(411) Global Location Number (GLN) of the party to invoice.</summary>
        BillToLocation = 411,

        /// <summary>(412) Global Location Number (GLN) of the party that sold the goods.</summary>
        PurchasedFromLocation = 412,

        /// <summary>(413) Global Location Number (GLN) of the final destination, to forward the goods to.</summary>
        ShipForLocation = 413,

        /// <summary>(414) Global Location Number (GLN) of a physical location.</summary>
        PhysicalLocation = 414,

        /// <summary>(415) Global Location Number (GLN) of the party that issues the invoice.</summary>
        InvoicingParty = 415,

        /// <summary>(416) Global Location Number (GLN) of the place of production or service.</summary>
        ProductionOrServiceLocation = 416,

        /// <summary>(417) Global Location Number (GLN) of a party.</summary>
        PartyLocation = 417,

        /// <summary>(420) Postal code to deliver to, without the country.</summary>
        ShipToPostalCode = 420,

        /// <summary>(421) Postal code to deliver to, after the three-digit ISO country code.</summary>
        ShipToPostalCodeWithCountry = 421,

        /// <summary>(422) Country of origin of the product.</summary>
        CountryOfOrigin = 422,

        /// <summary>(423) Country, or countries, of initial processing.</summary>
        CountryOfInitialProcessing = 423,

        /// <summary>(424) Country of processing.</summary>
        CountryOfProcessing = 424,

        /// <summary>(425) Country, or countries, of disassembly.</summary>
        CountryOfDisassembly = 425,

        /// <summary>(426) Country where the whole process took place.</summary>
        CountryOfFullProcessing = 426,

        /// <summary>(427) Region of the country of origin of the product.</summary>
        OriginSubdivision = 427,

        /// <summary>(4300) Company to deliver to.</summary>
        ShipToCompany = 4300,

        /// <summary>(4301) Name of the contact to deliver to.</summary>
        ShipToContactName = 4301,

        /// <summary>(4302) Address to deliver to, line 1.</summary>
        ShipToAddressLine1 = 4302,

        /// <summary>(4303) Address to deliver to, line 2.</summary>
        ShipToAddressLine2 = 4303,

        /// <summary>(4304) Suburb to deliver to.</summary>
        ShipToSuburb = 4304,

        /// <summary>(4305) Locality to deliver to.</summary>
        ShipToLocality = 4305,

        /// <summary>(4306) Region to deliver to.</summary>
        ShipToRegion = 4306,

        /// <summary>(4307) Country to deliver to, as a two-letter ISO code.</summary>
        ShipToCountry = 4307,

        /// <summary>(4308) Telephone number of the place to deliver to.</summary>
        ShipToPhone = 4308,

        /// <summary>(4309) Latitude and longitude of the place to deliver to.</summary>
        ShipToGeoLocation = 4309,

        /// <summary>(4310) Company to return to.</summary>
        ReturnToCompany = 4310,

        /// <summary>(4311) Name of the contact to return to.</summary>
        ReturnToContactName = 4311,

        /// <summary>(4312) Address to return to, line 1.</summary>
        ReturnToAddressLine1 = 4312,

        /// <summary>(4313) Address to return to, line 2.</summary>
        ReturnToAddressLine2 = 4313,

        /// <summary>(4314) Suburb to return to.</summary>
        ReturnToSuburb = 4314,

        /// <summary>(4315) Locality to return to.</summary>
        ReturnToLocality = 4315,

        /// <summary>(4316) Region to return to.</summary>
        ReturnToRegion = 4316,

        /// <summary>(4317) Country to return to, as a two-letter ISO code.</summary>
        ReturnToCountry = 4317,

        /// <summary>(4318) Postal code to return to.</summary>
        ReturnToPostalCode = 4318,

        /// <summary>(4319) Telephone number of the place to return to.</summary>
        ReturnToPhone = 4319,

        /// <summary>(4320) Description of the service code.</summary>
        ServiceDescription = 4320,

        /// <summary>(4321) Whether there are dangerous goods: 1 is yes, 0 is no.</summary>
        DangerousGoods = 4321,

        /// <summary>(4322) Whether the goods can be left without a signature or other confirmation: 1 is yes, 0 is no.</summary>
        AuthorityToLeave = 4322,

        /// <summary>(4323) Whether a signature is required: 1 is yes, 0 is no.</summary>
        SignatureRequired = 4323,

        /// <summary>(4324) Date and time before which the goods must not be delivered.</summary>
        NotBeforeDeliveryDateTime = 4324,

        /// <summary>(4325) Date and time after which the goods must not be delivered.</summary>
        NotAfterDeliveryDateTime = 4325,

        /// <summary>(4326) Release date.</summary>
        ReleaseDate = 4326,

        /// <summary>(4330) Maximum temperature, in degrees Fahrenheit.</summary>
        MaximumTemperatureFahrenheit = 4330,

        /// <summary>(4331) Maximum temperature, in degrees Celsius.</summary>
        MaximumTemperatureCelsius = 4331,

        /// <summary>(4332) Minimum temperature, in degrees Fahrenheit.</summary>
        MinimumTemperatureFahrenheit = 4332,

        /// <summary>(4333) Minimum temperature, in degrees Celsius.</summary>
        MinimumTemperatureCelsius = 4333,

        /// <summary>(7001) NATO Stock Number (NSN).</summary>
        NatoStockNumber = 7001,

        /// <summary>(7002) UNECE classification of meat carcasses and cuts.</summary>
        MeatCut = 7002,

        /// <summary>(7003) Expiration date and time.</summary>
        ExpirationDateTime = 7003,

        /// <summary>(7004) Active potency.</summary>
        ActivePotency = 7004,

        /// <summary>(7005) Catch area.</summary>
        CatchArea = 7005,

        /// <summary>(7006) First freeze date.</summary>
        FirstFreezeDate = 7006,

        /// <summary>(7007) Harvest date, or range of dates.</summary>
        HarvestDate = 7007,

        /// <summary>(7008) Species, for fishery purposes.</summary>
        AquaticSpecies = 7008,

        /// <summary>(7009) Fishing gear type.</summary>
        FishingGearType = 7009,

        /// <summary>(7010) Production method.</summary>
        ProductionMethod = 7010,

        /// <summary>(7011) Test by date, with an optional time.</summary>
        TestByDate = 7011,

        /// <summary>(7020) Refurbishment lot.</summary>
        RefurbishmentLot = 7020,

        /// <summary>(7021) Functional status.</summary>
        FunctionalStatus = 7021,

        /// <summary>(7022) Revision status.</summary>
        RevisionStatus = 7022,

        /// <summary>(7023) Global Individual Asset Identifier (GIAI) of an assembly.</summary>
        AssemblyAssetId = 7023,

        /// <summary>(7030) Processor number 0, after the three-digit ISO country code.</summary>
        Processor0 = 7030,

        /// <summary>(7031) Processor number 1, after the three-digit ISO country code.</summary>
        Processor1 = 7031,

        /// <summary>(7032) Processor number 2, after the three-digit ISO country code.</summary>
        Processor2 = 7032,

        /// <summary>(7033) Processor number 3, after the three-digit ISO country code.</summary>
        Processor3 = 7033,

        /// <summary>(7034) Processor number 4, after the three-digit ISO country code.</summary>
        Processor4 = 7034,

        /// <summary>(7035) Processor number 5, after the three-digit ISO country code.</summary>
        Processor5 = 7035,

        /// <summary>(7036) Processor number 6, after the three-digit ISO country code.</summary>
        Processor6 = 7036,

        /// <summary>(7037) Processor number 7, after the three-digit ISO country code.</summary>
        Processor7 = 7037,

        /// <summary>(7038) Processor number 8, after the three-digit ISO country code.</summary>
        Processor8 = 7038,

        /// <summary>(7039) Processor number 9, after the three-digit ISO country code.</summary>
        Processor9 = 7039,

        /// <summary>(7040) Unique Identification Code (UIC) of an ID issuer of EU 2018/574, with extension 1 and importer index.</summary>
        IdIssuerCode = 7040,

        /// <summary>(7041) UN/CEFACT freight unit type.</summary>
        FreightUnitType = 7041,

        /// <summary>(710) National Healthcare Reimbursement Number (NHRN) of Germany: PZN.</summary>
        HealthcareNumberGermany = 710,

        /// <summary>(711) National Healthcare Reimbursement Number (NHRN) of France: CIP.</summary>
        HealthcareNumberFrance = 711,

        /// <summary>(712) National Healthcare Reimbursement Number (NHRN) of Spain: CN.</summary>
        HealthcareNumberSpain = 712,

        /// <summary>(713) National Healthcare Reimbursement Number (NHRN) of Brazil: DRN.</summary>
        HealthcareNumberBrazil = 713,

        /// <summary>(714) National Healthcare Reimbursement Number (NHRN) of Portugal: AIM.</summary>
        HealthcareNumberPortugal = 714,

        /// <summary>(715) National Healthcare Reimbursement Number (NHRN) of the United States of America: NDC.</summary>
        HealthcareNumberUnitedStates = 715,

        /// <summary>(716) National Healthcare Reimbursement Number (NHRN) of Italy: AIC.</summary>
        HealthcareNumberItaly = 716,

        /// <summary>(717) National Healthcare Reimbursement Number (NHRN) of Costa Rica: sanitary register number.</summary>
        HealthcareNumberCostaRica = 717,

        /// <summary>(7230) Certification reference, AI 7230.</summary>
        Certification0 = 7230,

        /// <summary>(7231) Certification reference, AI 7231.</summary>
        Certification1 = 7231,

        /// <summary>(7232) Certification reference, AI 7232.</summary>
        Certification2 = 7232,

        /// <summary>(7233) Certification reference, AI 7233.</summary>
        Certification3 = 7233,

        /// <summary>(7234) Certification reference, AI 7234.</summary>
        Certification4 = 7234,

        /// <summary>(7235) Certification reference, AI 7235.</summary>
        Certification5 = 7235,

        /// <summary>(7236) Certification reference, AI 7236.</summary>
        Certification6 = 7236,

        /// <summary>(7237) Certification reference, AI 7237.</summary>
        Certification7 = 7237,

        /// <summary>(7238) Certification reference, AI 7238.</summary>
        Certification8 = 7238,

        /// <summary>(7239) Certification reference, AI 7239.</summary>
        Certification9 = 7239,

        /// <summary>(7240) Protocol ID.</summary>
        ProtocolId = 7240,

        /// <summary>(7241) AIDC media type: the kind of object that has the barcode.</summary>
        MediaType = 7241,

        /// <summary>(7242) Version Control Number (VCN).</summary>
        VersionControlNumber = 7242,

        /// <summary>(7250) Date of birth.</summary>
        DateOfBirth = 7250,

        /// <summary>(7251) Date and time of birth.</summary>
        DateTimeOfBirth = 7251,

        /// <summary>(7252) Biological sex.</summary>
        BiologicalSex = 7252,

        /// <summary>(7253) Family name of a person.</summary>
        FamilyName = 7253,

        /// <summary>(7254) Given name of a person.</summary>
        GivenName = 7254,

        /// <summary>(7255) Name suffix of a person.</summary>
        NameSuffix = 7255,

        /// <summary>(7256) Full name of a person.</summary>
        FullName = 7256,

        /// <summary>(7257) Address of a person.</summary>
        PersonAddress = 7257,

        /// <summary>(7258) Birth sequence of a baby, such as 1/2 for the first of two.</summary>
        BabyBirthSequence = 7258,

        /// <summary>(7259) Family name that identifies a baby.</summary>
        BabyOfFamilyName = 7259,

        /// <summary>(8001) Roll products: width, length, core diameter, direction and splices.</summary>
        RollDimensions = 8001,

        /// <summary>(8002) Cellular mobile telephone identifier.</summary>
        MobilePhoneId = 8002,

        /// <summary>(8003) Global Returnable Asset Identifier (GRAI).</summary>
        ReturnableAssetId = 8003,

        /// <summary>(8004) Global Individual Asset Identifier (GIAI).</summary>
        IndividualAssetId = 8004,

        /// <summary>(8005) Price per unit of measure.</summary>
        PricePerUnit = 8005,

        /// <summary>(8006) Identification of one piece of a product (ITIP).</summary>
        TradeItemPiece = 8006,

        /// <summary>(8007) International Bank Account Number (IBAN).</summary>
        Iban = 8007,

        /// <summary>(8008) Date and time of production.</summary>
        ProductionDateTime = 8008,

        /// <summary>(8009) Optically readable sensor indicator.</summary>
        SensorIndicator = 8009,

        /// <summary>(8010) Component/Part Identifier (CPID).</summary>
        ComponentPartId = 8010,

        /// <summary>(8011) Serial number of a Component/Part Identifier (CPID).</summary>
        ComponentPartSerialNumber = 8011,

        /// <summary>(8012) Software version.</summary>
        SoftwareVersion = 8012,

        /// <summary>(8013) Global Model Number (GMN).</summary>
        ModelNumber = 8013,

        /// <summary>(8014) Highly Individualised Device Registration Identifier (HIDRI, or MUDI).</summary>
        DeviceRegistrationId = 8014,

        /// <summary>(8017) Global Service Relation Number (GSRN) of the provider of a service.</summary>
        ServiceProviderRelation = 8017,

        /// <summary>(8018) Global Service Relation Number (GSRN) of the recipient of a service.</summary>
        ServiceRecipientRelation = 8018,

        /// <summary>(8019) Service Relation Instance Number (SRIN).</summary>
        ServiceRelationInstance = 8019,

        /// <summary>(8020) Payment slip reference number.</summary>
        PaymentSlipReference = 8020,

        /// <summary>(8026) Identification of the pieces of a product (ITIP) contained in a logistic unit.</summary>
        ContainedTradeItemPiece = 8026,

        /// <summary>(8030) Digital signature (DigSig).</summary>
        DigitalSignature = 8030,

        /// <summary>(8040) International Mobile Equipment Identity (IMEI).</summary>
        Imei = 8040,

        /// <summary>(8041) Second International Mobile Equipment Identity (IMEI2).</summary>
        Imei2 = 8041,

        /// <summary>(8042) Embedded SIM.</summary>
        EmbeddedSim = 8042,

        /// <summary>(8043) Physical SIM.</summary>
        PhysicalSim = 8043,

        /// <summary>(8110) Coupon code for use in North America.</summary>
        CouponCodeNorthAmerica = 8110,

        /// <summary>(8111) Loyalty points of a coupon.</summary>
        CouponLoyaltyPoints = 8111,

        /// <summary>(8112) Positive offer file coupon code for use in North America.</summary>
        PositiveOfferCouponNorthAmerica = 8112,

        /// <summary>(8200) Extended packaging URL.</summary>
        ProductUrl = 8200,

        /// <summary>(90) Information agreed between trading partners.</summary>
        MutuallyAgreed = 90,

        /// <summary>(91) Internal information of a company, AI 91.</summary>
        Internal91 = 91,

        /// <summary>(92) Internal information of a company, AI 92.</summary>
        Internal92 = 92,

        /// <summary>(93) Internal information of a company, AI 93.</summary>
        Internal93 = 93,

        /// <summary>(94) Internal information of a company, AI 94.</summary>
        Internal94 = 94,

        /// <summary>(95) Internal information of a company, AI 95.</summary>
        Internal95 = 95,

        /// <summary>(96) Internal information of a company, AI 96.</summary>
        Internal96 = 96,

        /// <summary>(97) Internal information of a company, AI 97.</summary>
        Internal97 = 97,

        /// <summary>(98) Internal information of a company, AI 98.</summary>
        Internal98 = 98,

        /// <summary>(99) Internal information of a company, AI 99.</summary>
        Internal99 = 99,
    }
}
