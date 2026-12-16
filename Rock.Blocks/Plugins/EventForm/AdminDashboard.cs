using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Concurrent;

using Rock.Attribute;
using Rock.Communication;
using Rock.Data;
using Rock.Model;
using Rock.Web.Cache;
using Rock.Blocks.Plugins.ViewModels;
using Rock.Blocks.Plugins.EventForm;
using Rock.Web;

namespace Rock.Blocks.Plugins.EventDashboard
{
    /// <summary>
    /// Registration Entry.
    /// </summary>
    /// <seealso cref="Rock.Blocks.RockObsidianBlockType" />

    [DisplayName( "Admin Dashboard" )]
    [Category( "Obsidian > Plugin > Event Form" )]
    [Description( "Obsidian Event Admin Dashboard" )]
    [IconCssClass( "fa fa-calendar-check" )]
    [SupportedSiteTypes( SiteType.Web )]

    #region Block Attributes

    [ContentChannelField( "Event Content Channel", key: AttributeKey.EventContentChannel, category: "General", required: true, order: 0 )]
    [ContentChannelField( "Event Details Content Channel", key: AttributeKey.EventDetailsContentChannel, category: "General", required: true, order: 1 )]
    [ContentChannelField( "Event Changes Content Channel", key: AttributeKey.EventChangesContentChannel, category: "General", required: true, order: 2 )]
    [ContentChannelField( "Event Details Changes Content Channel", key: AttributeKey.EventDetailsChangesContentChannel, category: "General", required: true, order: 3 )]
    [ContentChannelField( "Event Comments Content Channel", key: AttributeKey.EventCommentsContentChannel, category: "General", required: true, order: 4 )]

    [DefinedTypeField( "Locations Defined Type", key: AttributeKey.LocationList, category: "Lists", required: true, order: 0 )]
    [DefinedTypeField( "Ministries Defined Type", key: AttributeKey.MinistryList, category: "Lists", required: true, order: 1 )]
    [DefinedTypeField( "Budgets Defined Type", key: AttributeKey.BudgetList, category: "Lists", required: true, order: 2 )]
    [DefinedTypeField( "Drinks Defined Type", key: AttributeKey.DrinksList, category: "Lists", required: true, order: 3 )]
    [DefinedTypeField( "Ops Inventory Defined Type", key: AttributeKey.InventoryList, category: "Lists", required: true, order: 4 )]

    [LinkedPage( "Event Submission Form", key: AttributeKey.SubmissionPage, category: "Pages", required: true, order: 0 )]
    [LinkedPage( "User Dashboard", key: AttributeKey.UserDashboard, category: "Pages", required: true, order: 1 )]
    [LinkedPage( "Workflow Entry Page", key: AttributeKey.WorkflowEntryPage, category: "Pages", required: true, order: 2 )]
    [DefinedTypeField( "Support Services Defined Type", key: AttributeKey.SupportServicesList, category: "Security", required: true, order: 3 )]

    [SecurityRoleField( "Event Request Admin", key: AttributeKey.EventAdminRole, category: "Security", required: true, order: 0 )]
    [SecurityRoleField( "Room Request Admin", key: AttributeKey.RoomAdminRole, category: "Security", required: true, order: 1 )]

    [TextField( "Default Statuses", key: AttributeKey.DefaultStatuses, category: "Filters", defaultValue: "Submitted,In Progress,Pending Changes,Proposed Changes Denied,Changes Accepted by User", required: true, order: 0 )]
    [TextField( "Request Status Attribute Key", key: AttributeKey.RequestStatusAttrKey, category: "Filters", defaultValue: "RequestStatus", required: true, order: 1 )]
    [TextField( "Requested Resources Attribute Key", key: AttributeKey.RequestedResourcesAttrKey, category: "Filters", defaultValue: "RequestType", required: true, order: 2 )]
    [TextField( "Event Dates Attribute Key", key: AttributeKey.EventDatesAttrKey, category: "Filters", defaultValue: "EventDates", required: true, order: 3 )]
    [TextField( "Ministry Attribute Key", key: AttributeKey.MinistryAttrKey, category: "Filters", defaultValue: "Ministry", required: true, order: 4 )]
    [TextField( "Request is Valid Attribute Key", key: AttributeKey.IsValidAttrKey, category: "Filters", defaultValue: "RequestIsValid", required: true, order: 5 )]

    [TextField( "Shared With Attribute Key", key: AttributeKey.SharedWithAttrKey, category: "Sharing", defaultValue: "SharedWith", required: true, order: 0 )]
    [GroupTypeField( "Shared Event Group Type", "Group Type of groups that allow for seeing shared requests", false, "", "Sharing", 1, AttributeKey.SharingGroupType )]

    [WorkflowTypeField( "Request Action Worfklow", "Workflow to update request status", true, key: AttributeKey.RequestActionWorkflow, category: "Workflow" )]
    [WorkflowTypeField( "User Action Worfklow", "Workflow to update request status", true, key: AttributeKey.UserActionWorkflow, category: "Workflow" )]

    [TextField( "Details are Same Key", "Attribute Key for Is Same", key: AttributeKey.IsSameAttrKey, defaultValue: "IsSame", category: "Attributes", order: 1 )]
    [TextField( "Details Event Date", "Attribute Key for Event Date on Details", key: AttributeKey.DetailsEventDate, defaultValue: "EventDate", category: "Attributes", order: 3 )]
    [TextField( "Start Time Key", "Attribute Key for Start Time", key: AttributeKey.StartDateTime, defaultValue: "StartTime", category: "Attributes", order: 4 )]
    [TextField( "End Time Key", "Attribute Key for End Time", key: AttributeKey.EndDateTime, defaultValue: "EndTime", category: "Attributes", order: 5 )]
    [TextField( "Room", "Attribute Key for Room", key: AttributeKey.Rooms, defaultValue: "Rooms", category: "Attributes", order: 6 )]
    [TextField( "Start Buffer", "Attribute Key for Start Buffer", key: AttributeKey.StartBuffer, defaultValue: "StartBuffer", category: "Attributes", order: 7 )]
    [TextField( "End Buffer", "Attribute Key for End Buffer", key: AttributeKey.EndBuffer, defaultValue: "EndBuffer", category: "Attributes", order: 8 )]

    #endregion Block Attributes

    public class AdminDashboard : RockBlockType
    {
        #region Keys

        /// <summary>
        /// Attribute Key
        /// </summary>
        private static class AttributeKey
        {
            public const string EventContentChannel = "EventContentChannel";
            public const string EventChangesContentChannel = "EventChangesContentChannel";
            public const string EventDetailsContentChannel = "EventDetailsContentChannel";
            public const string EventDetailsChangesContentChannel = "EventDetailsChangesContentChannel";
            public const string EventCommentsContentChannel = "EventCommentsContentChannel";

            public const string LocationList = "LocationList";
            public const string MinistryList = "MinistryList";
            public const string BudgetList = "BudgetList";
            public const string DrinksList = "DrinksList";
            public const string InventoryList = "InventoryList";

            public const string SubmissionPage = "SubmissionPage";
            public const string WorkflowEntryPage = "WorkflowEntryPage";
            public const string AdminDashboard = "AdminDashboard";
            public const string UserDashboard = "UserDashboard";

            public const string EventAdminRole = "EventAdminRole";
            public const string RoomAdminRole = "RoomAdminRole";
            public const string SupportServicesList = "SupportServicesList";

            public const string DefaultStatuses = "DefaultStatuses";
            public const string RequestStatusAttrKey = "RequestStatusAttrKey";
            public const string RequestedResourcesAttrKey = "RequestedResourcesAttrKey";
            public const string EventDatesAttrKey = "EventDatesAttrKey";
            public const string MinistryAttrKey = "MinistryAttrKey";
            public const string IsValidAttrKey = "IsValidAttrKey";
            public const string RequestAttribute = "RequestAttribute";

            public const string RequestActionWorkflow = "RequestActionWorkflow";
            public const string UserActionWorkflow = "UserActionWorkflow";

            public const string SharedWithAttrKey = "SharedWithAttrKey";
            public const string SharingGroupType = "SharingGroupType";

            public const string IsSameAttrKey = "IsSameAttrKey";
            public const string DetailsEventDate = "DetailsEventDate";
            public const string StartDateTime = "StartDateTime";
            public const string EndDateTime = "EndDateTime";
            public const string Rooms = "Rooms";
            public const string StartBuffer = "StartBuffer";
            public const string EndBuffer = "EndBuffer";
        }

        /// <summary>
        /// Page Parameter
        /// </summary>
        private static class PageParameterKey
        {
            public const string RequestId = "Id";
        }

        #endregion Keys

        private ObsidianPluginsShared EventFormHelper = new ObsidianPluginsShared();
        protected List<DefinedValue> SupportServices { get; set; }

        #region Obsidian Block Type Overrides

        /// <summary>
        /// Gets the property values that will be sent to the browser.
        /// </summary>
        /// <returns>
        /// A collection of string/object pairs.
        /// </returns>
        public override object GetObsidianBlockInitialization()
        {
            var rockContext = new RockContext();
            Guid eventDatesAttrGuid = Guid.Empty;
            Guid requestStatusAttrGuid = Guid.Empty;
            Guid isSameAttrGuid = Guid.Empty;
            DashboardViewModel viewModel = null;

            SetProperties();
            if ( EventContentChannelId > 0 && EventDetailsContentChannelId > 0 && EventChangesContentChannelId > 0 && EventDetailsChangesContentChannelId > 0 )
            {
                viewModel = new DashboardViewModel();
                viewModel.eventDetailsCCId = EventDetailsContentChannelId;
                viewModel.commentsCCId = EventCommentsContentChannelId;
                viewModel.isEventAdmin = CheckSecurityRole( rockContext, AttributeKey.EventAdminRole );
                viewModel.isRoomAdmin = CheckSecurityRole( rockContext, AttributeKey.RoomAdminRole );

                //Lists
                Guid locationGuid = Guid.Empty;
                Guid ministryGuid = Guid.Empty;
                Guid budgetLineGuid = Guid.Empty;
                Guid drinksGuid = Guid.Empty;
                Guid inventoryGuid = Guid.Empty;
                var p = GetCurrentPerson();
                if ( Guid.TryParse( GetAttributeValue( AttributeKey.LocationList ), out locationGuid ) )
                {
                    DefinedType locationDT = new DefinedTypeService( rockContext ).Get( locationGuid );
                    var locs = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == locationDT.Id ).ToList();
                    locs.LoadAttributes();
                    viewModel.locations = locs;
                }
                if ( Guid.TryParse( GetAttributeValue( AttributeKey.MinistryList ), out ministryGuid ) )
                {
                    DefinedType ministryDT = new DefinedTypeService( rockContext ).Get( ministryGuid );
                    var min = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == ministryDT.Id ).ToList();
                    min.LoadAttributes();
                    viewModel.ministries = min.ToList();
                }
                if ( Guid.TryParse( GetAttributeValue( AttributeKey.BudgetList ), out budgetLineGuid ) )
                {
                    DefinedType budgetDT = new DefinedTypeService( rockContext ).Get( budgetLineGuid );
                    var budget = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == budgetDT.Id ).ToList();
                    budget.LoadAttributes();
                    viewModel.budgetLines = budget.ToList();
                }
                if ( Guid.TryParse( GetAttributeValue( AttributeKey.DrinksList ), out drinksGuid ) )
                {
                    DefinedType drinkDT = new DefinedTypeService( rockContext ).Get( drinksGuid );
                    var drinks = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == drinkDT.Id ).ToList();
                    drinks.LoadAttributes();
                    viewModel.drinks = drinks.ToList();
                }
                if ( Guid.TryParse( GetAttributeValue( AttributeKey.InventoryList ), out inventoryGuid ) )
                {
                    DefinedType invDT = new DefinedTypeService( rockContext ).Get( inventoryGuid );
                    var inventory = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == invDT.Id ).ToList();
                    inventory.LoadAttributes();
                    viewModel.inventory = inventory.ToList();
                }

                //Attributes
                string requestStatusAttrKey = GetAttributeValue( AttributeKey.RequestStatusAttrKey );
                if ( !String.IsNullOrEmpty( requestStatusAttrKey ) )
                {
                    viewModel.requestStatus = EventFormHelper.GetCommonAttributeEntityBag( new AttributeService( rockContext ).Queryable().First( a => a.EntityTypeId == 208 && a.EntityTypeQualifierColumn == "ContentChannelTypeId" && a.EntityTypeQualifierValue == EventContentChannelTypeId.ToString() && a.Key == requestStatusAttrKey ) );
                }
                string resourcesAttrKey = GetAttributeValue( AttributeKey.RequestedResourcesAttrKey );
                if ( !String.IsNullOrEmpty( resourcesAttrKey ) )
                {
                    viewModel.requestType = EventFormHelper.GetCommonAttributeEntityBag( new AttributeService( rockContext ).Queryable().First( a => a.EntityTypeId == 208 && a.EntityTypeQualifierColumn == "ContentChannelTypeId" && a.EntityTypeQualifierValue == EventContentChannelTypeId.ToString() && a.Key == resourcesAttrKey ) );
                }

                List<string> defaultStatuses = GetAttributeValue( AttributeKey.DefaultStatuses ).Split( ',' ).ToList();
                viewModel.defaultStatuses = defaultStatuses;

                Guid? workflowGuid = GetAttributeValue( AttributeKey.RequestActionWorkflow ).AsGuidOrNull();
                if ( workflowGuid.HasValue )
                {
                    WorkflowType wf = new WorkflowTypeService( rockContext ).Get( workflowGuid.Value );
                    Dictionary<string, string> queryParams = new Dictionary<string, string>();
                    queryParams.Add( "WorkflowTypeId", wf.Id.ToString() );
                    viewModel.workflowURL = this.GetLinkedPageUrl( AttributeKey.WorkflowEntryPage, queryParams );
                }
            }
            return viewModel;
        }

        #endregion Obsidian Block Type Overrides

        #region Properties

        private int EventContentChannelId { get; set; }
        private int EventContentChannelTypeId { get; set; }
        private int EventDetailsContentChannelId { get; set; }
        private int EventDetailsContentChannelTypeId { get; set; }
        private int EventChangesContentChannelId { get; set; }
        private int EventDetailsChangesContentChannelId { get; set; }
        private int EventCommentsContentChannelId { get; set; }

        #endregion

        #region Block Actions

        [BlockAction]
        public BlockActionResult PartialApproval( string id, List<string> approved, List<string> denied, List<EventPartialApproval> events, string notes )
        {
            try
            {
                SetProperties();
                var p = GetCurrentPerson();
                RockContext rockContext = new RockContext();
                ContentChannelItemService cci_svc = new ContentChannelItemService( rockContext );
                ContentChannelItemAssociationService ccia_svc = new ContentChannelItemAssociationService( rockContext );
                ContentChannelItem item = cci_svc.Get( id );
                ContentChannelItemAssociation changesAssoc = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId );
                ContentChannelItem changes = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId ).ChildContentChannelItem;
                List<ContentChannelItem> details = item.ChildItems.Where( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).Select( ci => ci.ChildContentChannelItem ).ToList();

                item.LoadAttributes();
                changes.LoadAttributes();

                //Update that our admin has made a change to this request
                item.ModifiedByPersonAliasId = p.PrimaryAliasId;
                item.ModifiedDateTime = RockDateTime.Now;

                //Request Approved Changes
                for ( var i = 0; i < approved.Count(); i++ )
                {
                    if ( approved[i] == "Title" )
                    {
                        item.Title = changes.Title;
                    }
                    else
                    {
                        item.SetAttributeValue( approved[i], changes.GetAttributeValue( approved[i] ) );
                    }
                }
                for ( var i = 0; i < denied.Count(); i++ )
                {
                    if ( denied[i] == "Title" )
                    {
                        changes.Title = item.Title;
                    }
                    else
                    {
                        changes.SetAttributeValue( denied[i], item.GetAttributeValue( denied[i] ) );
                    }
                }
                List<String> resources = new List<string>();
                if ( item.GetAttributeValue( "NeedsSpace" ) == "True" )
                {
                    resources.Add( "Room" );
                }
                if ( item.GetAttributeValue( "NeedsCatering" ) == "True" )
                {
                    resources.Add( "Catering" );
                }
                if ( item.GetAttributeValue( "NeedsOpsAccommodations" ) == "True" )
                {
                    resources.Add( "Extra Resources" );
                }
                if ( item.GetAttributeValue( "NeedsChildCare" ) == "True" )
                {
                    resources.Add( "Childcare" );
                }
                if ( item.GetAttributeValue( "NeedsChildCareCatering" ) == "True" )
                {
                    resources.Add( "Childcare Catering" );
                }
                if ( item.GetAttributeValue( "NeedsRegistration" ) == "True" )
                {
                    resources.Add( "Registration" );
                }
                if ( item.GetAttributeValue( "NeedsWebCalendar" ) == "True" )
                {
                    resources.Add( "Web Calendar" );
                }
                if ( item.GetAttributeValue( "NeedsPublicity" ) == "True" )
                {
                    resources.Add( "Publicity" );
                }
                if ( item.GetAttributeValue( "NeedsProductionAccommodations" ) == "True" )
                {
                    resources.Add( "Production" );
                }
                if ( item.GetAttributeValue( "NeedsOnline" ) == "True" )
                {
                    resources.Add( "Online Event" );
                }
                item.SetAttributeValue( "RequestType", String.Join( ",", resources ) );
                item.SaveAttributeValues();
                changes.SetAttributeValue( "RequestType", String.Join( ",", resources ) );
                changes.SaveAttributeValues();

                //Event Details Approved Changes
                details.LoadAttributes();
                for ( var i = 0; i < details.Count(); i++ )
                {
                    var eventChanges = events.FirstOrDefault( e => e.eventidKey == details[i].IdKey );
                    var detailChangesAssoc = details[i].ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                    var detailChanges = detailChangesAssoc.ChildContentChannelItem;
                    if ( eventChanges != null )
                    {
                        detailChanges.LoadAttributes();
                        for ( var k = 0; k < eventChanges.approvedAttrs.Count(); k++ )
                        {
                            details[i].SetAttributeValue( eventChanges.approvedAttrs[k], detailChanges.GetAttributeValue( eventChanges.approvedAttrs[k] ) );
                        }
                        for ( var k = 0; k < eventChanges.deniedAttrs.Count(); k++ )
                        {
                            detailChanges.SetAttributeValue( eventChanges.deniedAttrs[k], details[i].GetAttributeValue( eventChanges.deniedAttrs[k] ) );
                        }
                        details[i].SaveAttributeValues();
                        detailChanges.SaveAttributeValues();
                    }
                }
                rockContext.SaveChanges();

                //Check for Other Unresolved Changes
                bool hasUnresolvedChange = false;
                foreach ( var attr in item.Attributes )
                {
                    if ( attr.Key == "RequestIsValid" || attr.Key == "RequestErrors" )
                    {
                        //Outliers that cause the request not to resolve but don't matter from a data standpoint
                        continue;
                    }
                    if ( item.GetAttributeValue( attr.Key ) != changes.GetAttributeValue( attr.Key ) )
                    {
                        hasUnresolvedChange = true;
                        break;
                    }
                }
                if ( !hasUnresolvedChange )
                {
                    //Only need to check the details if we haven't already found one on the parent item
                    foreach ( ContentChannelItem detail in details )
                    {
                        var detailChangesAssoc = detail.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                        var detailChanges = detailChangesAssoc.ChildContentChannelItem;
                        detailChanges.LoadAttributes();

                        foreach ( var attr in detail.Attributes )
                        {
                            if ( attr.Key == "EventIsValid" )
                            {
                                //Outliers that cause the request not to resolve but don't matter from a data standpoint
                                continue;
                            }
                            if ( detail.GetAttributeValue( attr.Key ) != detailChanges.GetAttributeValue( attr.Key ) )
                            {
                                hasUnresolvedChange = true;
                                break;
                            }
                        }
                    }
                }

                if ( !hasUnresolvedChange )
                {
                    cci_svc.Delete( changes );
                    ccia_svc.Delete( changesAssoc );

                    for ( var i = 0; i < details.Count(); i++ )
                    {
                        var detailChangesAssoc = details[i].ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                        var detailChanges = detailChangesAssoc.ChildContentChannelItem;

                        cci_svc.Delete( detailChanges );
                        ccia_svc.Delete( detailChangesAssoc );
                    }
                    rockContext.SaveChanges();

                    //If last Support Service was Resolved, update Request Status
                    bool hasUnresolvedService = false;
                    foreach ( DefinedValue service in SupportServices )
                    {
                        string? attr = service.GetAttributeValue( "ServiceAttributeKey" );
                        if ( !String.IsNullOrEmpty( attr ) )
                        {
                            bool? needsService = item.GetAttributeValue( attr ).AsBooleanOrNull();
                            if ( needsService.HasValue && needsService.Value )
                            {
                                string? status = service.GetAttributeValue( "StatusAttributeKey" );
                                if ( !String.IsNullOrEmpty( status ) )
                                {
                                    int? serviceStatus = item.GetAttributeValue( status ).AsIntegerOrNull();
                                    if ( serviceStatus == 0 )
                                    {
                                        hasUnresolvedService = true;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    if ( !hasUnresolvedService )
                    {
                        item.SetAttributeValue( "RequestStatus", "Confirmed" );
                        item.SaveAttributeValue( "RequestStatus" );

                        EventFormShared helper = new EventFormShared();
                        var guids = GetAttributeValues( AttributeKey.UserDashboard ).AsGuidOrNullList();
                        Page dashboard = new PageService( rockContext ).Get( guids.First().Value );

                        helper.ConfirmedNotification( item, p, new PageReference( dashboard.Id ), GetAttributeValue( AttributeKey.SharedWithAttrKey ), GetAttributeValue( AttributeKey.SharingGroupType ).AsGuidOrNull() );
                    }
                    else
                    {
                        item.SetAttributeValue( "RequestStatus", "Pending Confirmation" );
                        item.SaveAttributeValue( "RequestStatus" );
                    }
                }
                else
                {
                    //Notifications
                    ConcurrentBag<Task> taskBag = new ConcurrentBag<Task>();
                    Task task = new Task( () =>
                    {
                        PartialApprovalNotifications( item, approved, denied, events, notes );
                    } );
                    taskBag.Add( task );
                    task.Start();
                }

                return ActionOk( new { id = id } );
            }
            catch ( Exception e )
            {
                ExceptionLogService.LogException( e );
                return ActionBadRequest( e.Message );
            }
        }

        [BlockAction]
        public BlockActionResult GetRequestDetails( string id )
        {
            GetRequestResponse response = new GetRequestResponse();
            RockContext context = new RockContext();
            SetProperties();
            var item = new ContentChannelItemService( context ).Get( id );
            if ( item == null )
            {
                return ActionOk( new { isError = true, errorMessage = "Request does not exist" } );
            }
            if ( item.ContentChannelId == EventChangesContentChannelId )
            {
                var parent = item.ParentItems.FirstOrDefault( pi => pi.ContentChannelItem.ContentChannelId == EventContentChannelId );
                if ( parent != null )
                {
                    item = parent.ContentChannelItem;
                }
            }
            response.request = EventFormHelper.GetCommonContentChannelItemEntityBag( item );
            response.request.Id = item.Id;
            item.LoadAttributes();
            response.request.LoadAttributesAndValuesForPublicEdit( item, RequestContext.CurrentPerson, false );
            var requestchanges = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId ).FirstOrDefault();
            if ( requestchanges != null )
            {
                response.requestPendingChanges = EventFormHelper.GetCommonContentChannelItemEntityBag( requestchanges.ChildContentChannelItem );
                requestchanges.ChildContentChannelItem.LoadAttributes();
                response.requestPendingChanges.LoadAttributesAndValuesForPublicEdit( requestchanges.ChildContentChannelItem, RequestContext.CurrentPerson, false );
            }
            var details = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).Select( i => i.ChildContentChannelItem ).ToList();
            response.details = details.Select( i =>
            {
                var detail = new Details() { detail = EventFormHelper.GetCommonContentChannelItemEntityBag( i ) };
                i.LoadAttributes();
                detail.detail.LoadAttributesAndValuesForPublicEdit( i, RequestContext.CurrentPerson, false );
                return detail;
            } ).ToList();
            for ( int i = 0; i < details.Count(); i++ )
            {
                var detailChanges = details[i].ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                if ( detailChanges != null )
                {
                    response.details[i].detailPendingChanges = EventFormHelper.GetCommonContentChannelItemEntityBag( detailChanges.ChildContentChannelItem );
                    detailChanges.ChildContentChannelItem.LoadAttributes();
                    response.details[i].detailPendingChanges.LoadAttributesAndValuesForPublicEdit( detailChanges.ChildContentChannelItem, RequestContext.CurrentPerson, false );
                }
            }
            response.comments = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventCommentsContentChannelId ).Select( ci =>
            {
                var comment = new Comment { comment = EventFormHelper.GetCommonContentChannelItemEntityBag( ci.ChildContentChannelItem ), createdBy = ci.ChildContentChannelItem.CreatedByPersonName };
                ci.ChildContentChannelItem.LoadAttributes();
                comment.comment.LoadAttributesAndValuesForPublicView( ci.ChildContentChannelItem, RequestContext.CurrentPerson );
                return comment;
            } ).ToList();
            response.createdBy = EventFormHelper.GetCommonPersonEntityBag( item.CreatedByPersonAlias.Person );
            response.modifiedBy = EventFormHelper.GetCommonPersonEntityBag( item.ModifiedByPersonAlias.Person );

            //Get Conflicts
            response.conflicts = GetConflicts( item, details );
            if ( requestchanges != null )
            {
                response.changesConflicts = GetConflicts( requestchanges.ChildContentChannelItem, details.Select( cci => cci.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId ).ChildContentChannelItem ).ToList(), item.Id );
            }

            return ActionOk( response );
        }

        [BlockAction]
        public BlockActionResult FilterRequests( string opt, Filters filters = null )
        {
            SetProperties();
            if ( opt != "All" && filters == null )
            {
                filters = new Filters();
            }
            DashboardViewModel viewModel = new DashboardViewModel();
            if ( opt == "Submitted" )
            {
                filters.statuses = new List<string>() { "Submitted" };
                viewModel.submittedEvents = LoadByStatus( "Submitted" );// LoadByStatusFromSQL( "Submitted" );// LoadByStatus( filters );
            }
            else if ( opt == "PendingChanges" )
            {
                filters.statuses = new List<string>() { "Pending Changes", "Changes Accepted by User", "Cancelled by User" };
                viewModel.changedEvents = LoadByStatus( "Pending Changes,Changes Accepted by User,Cancelled by User" );// LoadByStatusFromSQL( "Pending Changes, Changes Accepted by User, Cancelled by User" );//LoadByStatus( filters );
            }
            else if ( opt == "InProgress" )
            {
                filters.statuses = new List<string>() { "In Progress" };
                viewModel.inprogressEvents = LoadByStatus( "In Progress" );// LoadByStatusFromSQL( "In Progress" );//LoadByStatus( filters );
            }
            else
            {
                viewModel.events = LoadRequests( filters );
            }
            return ActionOk( viewModel );
        }

        [BlockAction]
        public BlockActionResult ChangeStatus( string id, string status, bool denyWithComments = false )
        {
            try
            {
                RockContext rockContext = new RockContext();
                var p = GetCurrentPerson();
                SetProperties();
                string requestStatusAttrKey = GetAttributeValue( AttributeKey.RequestStatusAttrKey );
                string url = "";
                var cci_svc = new ContentChannelItemService( rockContext );
                var ccia_svc = new ContentChannelItemAssociationService( rockContext );
                ContentChannelItem item = cci_svc.Get( id );
                item.LoadAttributes();
                string currentStatus = item.GetAttributeValue( requestStatusAttrKey );
                item.ModifiedByPersonAliasId = p.PrimaryAliasId;
                item.ModifiedDateTime = RockDateTime.Now;
                if ( currentStatus == "Pending Changes" )
                {
                    if ( status == "Pending Confirmation" || status == "Confirmed" || status == "In Progress" )
                    {
                        //From Pending to Approved, update all attribute values and delete the pending changes items 
                        var changesAssoc = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId );
                        if ( changesAssoc != null )
                        {
                            var changes = changesAssoc.ChildContentChannelItem;
                            changes.LoadAttributes();
                            item.Title = changes.Title;
                            foreach ( var av in item.AttributeValues )
                            {
                                item.SetAttributeValue( av.Key, changes.AttributeValues[av.Key].Value );
                            }
                            item.SaveAttributeValues();
                            cci_svc.Delete( changes );
                            ccia_svc.Delete( changesAssoc );
                            var events = item.ChildItems.Where( ci => ci.ChildContentChannelItem != null && ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).ToList();
                            for ( int i = 0; i < events.Count(); i++ )
                            {
                                events[i].ChildContentChannelItem.LoadAttributes();
                                var eventChanges = events[i].ChildContentChannelItem.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                                eventChanges.ChildContentChannelItem.LoadAttributes();
                                foreach ( var av in events[i].ChildContentChannelItem.AttributeValues )
                                {
                                    events[i].ChildContentChannelItem.SetAttributeValue( av.Key, eventChanges.ChildContentChannelItem.AttributeValues[av.Key].Value );
                                }
                                events[i].ChildContentChannelItem.SaveAttributeValues();
                                cci_svc.Delete( eventChanges.ChildContentChannelItem );
                                ccia_svc.Delete( eventChanges );
                            }
                        }
                    }
                }
                if ( status == "Proposed Changes Denied" && !denyWithComments )
                {
                    //Remove Pending Changes items because they were not approved
                    var changesAssoc = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId );
                    if ( changesAssoc != null )
                    {
                        var changes = changesAssoc.ChildContentChannelItem;
                        cci_svc.Delete( changes );
                        ccia_svc.Delete( changesAssoc );
                        var events = item.ChildItems.Where( ci => ci.ChildContentChannelItem != null && ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).ToList();
                        for ( int i = 0; i < events.Count(); i++ )
                        {
                            var eventChanges = events[i].ChildContentChannelItem.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                            cci_svc.Delete( eventChanges.ChildContentChannelItem );
                            ccia_svc.Delete( eventChanges );
                        }
                        rockContext.SaveChanges();
                    }
                }

                rockContext.SaveChanges();
                item.SetAttributeValue( requestStatusAttrKey, status );
                item.SaveAttributeValue( requestStatusAttrKey );

                if ( status == "Denied" || ( status == "Proposed Changes Denied" && denyWithComments ) )
                {
                    url = LaunchWorkflow( item.Id, status );
                }
                else
                {
                    ConcurrentBag<Task> taskBag = new ConcurrentBag<Task>();
                    Task task = new Task( () =>
                    {
                        StatusChangeNotification( item, status );
                    } );
                    taskBag.Add( task );
                    task.Start();
                }
                return ActionOk( new { status = item.GetAttributeValue( requestStatusAttrKey ), url = url } );
            }
            catch ( Exception e )
            {
                ExceptionLogService.LogException( e );
                return ActionBadRequest( e.Message );
            }
        }

        [BlockAction]
        public BlockActionResult AddComment( string id, string message, List<string> tags )
        {
            try
            {
                RockContext rockContext = new RockContext();
                SetProperties();
                Person p = GetCurrentPerson();
                ContentChannelItemService cci_svc = new ContentChannelItemService( rockContext );
                ContentChannelItem request = cci_svc.Get( id );
                ContentChannel commentChannel = new ContentChannelService( rockContext ).Get( EventCommentsContentChannelId );
                ContentChannelItem comment = new ContentChannelItem()
                {
                    ContentChannelId = EventCommentsContentChannelId,
                    ContentChannelTypeId = commentChannel.ContentChannelTypeId,
                    Title = "Comment From " + p.FullName + " for " + request.Title + " on " + RockDateTime.Now.ToString( "M/d/yy h:mm tt" ),
                    Content = message,
                    CreatedByPersonAliasId = p.PrimaryAliasId,
                    ModifiedByPersonAliasId = p.PrimaryAliasId,
                    CreatedDateTime = RockDateTime.Now,
                    ModifiedDateTime = RockDateTime.Now
                };
                cci_svc.Add( comment );
                rockContext.SaveChanges(); //Disable Pre/Post Save
                comment.LoadAttributes();
                if ( comment.Attributes.ContainsKey( "Tags" ) )
                {
                    comment.SetAttributeValue( "Tags", String.Join( ", ", tags ) );
                    comment.SaveAttributeValue( "Tags" );
                }

                //We want the request to move to the top of the stack when a note is added
                request.ModifiedDateTime = RockDateTime.Now;

                //Add association between comment and request
                var assocSvc = new ContentChannelItemAssociationService( rockContext );
                var order = assocSvc.Queryable().AsNoTracking()
                    .Where( a => a.ContentChannelItemId == request.Id )
                    .Select( a => ( int? ) a.Order )
                    .DefaultIfEmpty()
                    .Max();
                var assoc = new ContentChannelItemAssociation();
                assoc.ContentChannelItemId = request.Id;
                assoc.ChildContentChannelItemId = comment.Id;
                assoc.Order = order.HasValue ? order.Value + 1 : 0;
                assocSvc.Add( assoc );

                rockContext.SaveChanges();

                ConcurrentBag<Task> taskBag = new ConcurrentBag<Task>();
                Task task = new Task( () =>
                {
                    CommentNotification( comment, request, tags );
                } );
                taskBag.Add( task );
                task.Start();

                var bag = EventFormHelper.GetCommonContentChannelItemEntityBag( comment );
                return ActionOk( new { createdBy = p.FullName, comment = bag } );
            }
            catch ( Exception e )
            {
                ExceptionLogService.LogException( e );
                return ActionBadRequest( e.Message );
            }
        }

        [BlockAction]
        public BlockActionResult AddBuffer( List<BufferData> data )
        {
            try
            {
                ContentChannelItemService cci_svc = new ContentChannelItemService( new RockContext() );
                for ( int i = 0; i < data.Count(); i++ )
                {
                    ContentChannelItem item = cci_svc.Get( data[i].idKey );
                    item.LoadAttributes();
                    item.SetAttributeValue( "StartBuffer", data[i].start );
                    item.SetAttributeValue( "EndBuffer", data[i].end );
                    item.SaveAttributeValues();
                }
                return ActionOk( new { success = true } );
            }
            catch ( Exception e )
            {
                ExceptionLogService.LogException( e );
                return ActionBadRequest( e.Message );
            }
        }

        #endregion Block Actions

        #region Helpers
        /// <summary>
        /// Loads the requests
        /// </summary>
        /// <returns></returns>
        private List<ContentChannelItemBag> LoadRequests( Filters filters = null )
        {
            int? id = PageParameter( PageParameterKey.RequestId ).AsIntegerOrNull();
            ContentChannelItem item = new ContentChannelItem();
            List<ContentChannelItem> itemList = new List<ContentChannelItem>();
            IEnumerable<ContentChannelItem> items = null;
            RockContext context = new RockContext();
            AttributeValueService av_svc = new AttributeValueService( context );
            var p = GetCurrentPerson();

            if ( filters == null )
            {
                //Default Filters
                filters = new Filters()
                {
                    statuses = GetAttributeValue( AttributeKey.DefaultStatuses ).Split( ',' ).Select( i => i.Trim() ).ToList(),
                };
                filters.eventModified = new DateRangeParts()
                {
                    lowerValue = RockDateTime.Now.AddDays( -14 ).ToString( "yyyy-MM-dd" ),
                    upperValue = RockDateTime.Now.ToString( "yyyy-MM-dd" )
                };
            }

            items = new ContentChannelItemService( new RockContext() ).Queryable().Where( cci => cci.ContentChannelId == EventContentChannelId );//.ToList();
            items.First().LoadAttributes();

            IEnumerable<ContentChannelItem> filtered_items = null;
            string requestStatusAttrKey = GetAttributeValue( AttributeKey.RequestStatusAttrKey );
            var requestStatusAttr = items.First().Attributes[requestStatusAttrKey];
            string resourcesAttrKey = GetAttributeValue( AttributeKey.RequestedResourcesAttrKey );
            var requestResourcesAttr = items.First().Attributes[resourcesAttrKey];
            string eventDatesAttrKey = GetAttributeValue( AttributeKey.EventDatesAttrKey );
            var eventDatesAttr = items.First().Attributes[eventDatesAttrKey];
            string ministryAttrKey = GetAttributeValue( AttributeKey.MinistryAttrKey );
            var ministryAttr = items.First().Attributes[ministryAttrKey];

            if ( filters.eventModified != null && ( !String.IsNullOrEmpty( filters.eventModified.lowerValue ) || !String.IsNullOrEmpty( filters.eventModified.upperValue ) ) )
            {
                if ( !String.IsNullOrEmpty( filters.eventModified.lowerValue ) && !String.IsNullOrEmpty( filters.eventModified.upperValue ) )
                {
                    filtered_items = items.Where( i => i.ModifiedDateTime >= DateTime.Parse( filters.eventModified.lowerValue ) && i.ModifiedDateTime <= DateTime.Parse( filters.eventModified.upperValue ).EndOfDay() );
                }
                else
                {
                    if ( !String.IsNullOrEmpty( filters.eventModified.lowerValue ) )
                    {
                        filtered_items = items.Where( i => i.ModifiedDateTime >= DateTime.Parse( filters.eventModified.lowerValue ) );
                    }
                    if ( !String.IsNullOrEmpty( filters.eventModified.upperValue ) )
                    {
                        filtered_items = items.Where( i => i.ModifiedDateTime <= DateTime.Parse( filters.eventModified.upperValue ).EndOfDay() );
                    }
                }
                //Don't include drafts in the recently modified
                var requestStatuses = av_svc.Queryable().Where( av => av.AttributeId == requestStatusAttr.Id && av.Value != "Draft" );
                filtered_items = filtered_items.Join( requestStatuses,
                        i => i.Id,
                        av => av.EntityId,
                        ( i, av ) => i
                    );
            }
            if ( filtered_items == null )
            {
                filtered_items = items;
            }
            filtered_items = filtered_items.Where( i =>
            {
                bool meetsCriteria = true;
                if ( !String.IsNullOrEmpty( filters.submitter ) )
                {
                    if ( !i.CreatedByPersonName.ToLower().Contains( filters.submitter.ToLower() ) && !i.ModifiedByPersonName.ToLower().Contains( filters.submitter.ToLower() ) )
                    {
                        meetsCriteria = false;
                    }
                }
                if ( !String.IsNullOrEmpty( filters.title ) )
                {
                    if ( !i.Title.ToLower().Contains( filters.title.ToLower() ) )
                    {
                        meetsCriteria = false;
                    }
                }

                return meetsCriteria;
            } );
            if ( filters.eventDates != null && ( !String.IsNullOrEmpty( filters.eventDates.lowerValue ) || !String.IsNullOrEmpty( filters.eventDates.upperValue ) ) )
            {
                DateTime? lowerValue = null;
                DateTime? upperValue = null;
                if ( !String.IsNullOrEmpty( filters.eventDates.lowerValue ) )
                {
                    lowerValue = DateTime.Parse( filters.eventDates.lowerValue );
                }
                if ( !String.IsNullOrEmpty( filters.eventDates.upperValue ) )
                {
                    upperValue = DateTime.Parse( filters.eventDates.upperValue );
                }
                if ( lowerValue.HasValue || upperValue.HasValue )
                {
                    var eventDates = av_svc.Queryable().Where( av => av.AttributeId == eventDatesAttr.Id ).ToList().Where( av =>
                    {
                        bool dateInRange = false;

                        List<DateTime> dates = av.Value != "" ? av.Value.Split( ',' ).Select( d => DateTime.Parse( d.Trim() ) ).ToList() : new List<DateTime>();
                        for ( int i = 0; i < dates.Count(); i++ )
                        {
                            if ( lowerValue.HasValue && upperValue.HasValue )
                            {
                                if ( dates[i] >= lowerValue.Value && dates[i] <= upperValue.Value )
                                {
                                    dateInRange = true;
                                }
                            }
                            else
                            {
                                if ( lowerValue.HasValue )
                                {
                                    if ( dates[i] >= lowerValue.Value )
                                    {
                                        dateInRange = true;
                                    }
                                }
                                if ( upperValue.HasValue )
                                {
                                    if ( dates[i] <= upperValue.Value )
                                    {
                                        dateInRange = true;
                                    }
                                }
                            }

                        }
                        return dateInRange;
                    } );
                    filtered_items = filtered_items.Join( eventDates,
                            i => i.Id,
                            av => av.EntityId,
                            ( i, av ) => i
                        );
                }
            }
            if ( filters.resources != null && filters.resources.Count() > 0 )
            {
                var requestedResources = av_svc.Queryable().Where( av => av.AttributeId == requestResourcesAttr.Id ).ToList().Where( av =>
                {
                    var resources = av.Value.Split( ',' ).Select( v => v.Trim() ).ToList();
                    var intersect = filters.resources.Intersect( resources );
                    if ( intersect.Count() > 0 )
                    {
                        return true;
                    }
                    return false;
                } );
                filtered_items = filtered_items.Join( requestedResources,
                        i => i.Id,
                        av => av.EntityId,
                        ( i, av ) => i
                    );
            }
            if ( filters.statuses.Count() > 0 )
            {
                filters.statuses = filters.statuses.Select( s => s.Trim() ).ToList();
                var requestStatuses = av_svc.Queryable().Where( av => av.AttributeId == requestStatusAttr.Id && filters.statuses.Contains( av.Value ) );
                filtered_items = filtered_items.Join( requestStatuses,
                        i => i.Id,
                        av => av.EntityId,
                        ( i, av ) => i
                    );
            }
            if ( !String.IsNullOrEmpty( filters.ministry ) )
            {
                var ministries = av_svc.Queryable().Where( av => av.AttributeId == ministryAttr.Id && av.Value.ToLower() == filters.ministry.ToLower() );
                filtered_items = filtered_items.Join( ministries,
                        i => i.Id,
                        av => av.EntityId,
                        ( i, av ) => i
                    );
            }

            itemList = filtered_items.ToList();

            //Make sure desired item is in list
            if ( id.HasValue )
            {
                var exists = items.FirstOrDefault( i => i.Id == id.Value );
                if ( exists == null )
                {
                    item = new ContentChannelItemService( context ).Get( id.Value );
                    if ( item != null )
                    {
                        if ( item.ContentChannelId == EventChangesContentChannelId )
                        {
                            var parent = item.ParentItems.FirstOrDefault( pi => pi.ContentChannelItem.ContentChannelId == EventContentChannelId );
                            if ( parent != null )
                            {
                                item = parent.ContentChannelItem;
                                exists = items.FirstOrDefault( i => i.Id == item.Id );
                                if ( exists == null )
                                {
                                    itemList.Add( item );
                                }
                            }
                        }
                        else
                        {
                            itemList.Add( item );
                        }
                    }
                }
            }
            var events = itemList.OrderByDescending( i => i.ModifiedDateTime ).Select( cci =>
            {
                var bag = EventFormHelper.GetCommonContentChannelItemEntityBag( cci );
                bag.CreatedBy = cci.CreatedByPersonName;
                bag.ModifiedBy = cci.ModifiedByPersonName;
                bag.Id = cci.Id;
                cci.LoadAttributes();
                bag.LoadAttributesAndValuesForPublicView( cci, RequestContext.CurrentPerson );
                return bag;
            } ).ToList();
            return events.Select( e =>
            {
                int? entityId = Rock.Utility.IdHasher.Instance.GetId( e.IdKey );
                var i = itemList.FirstOrDefault( il => il.Id == entityId );
                var comments = i.ChildItems.Where( ci => ci.ChildContentChannelItem.ContentChannelId == EventCommentsContentChannelId ).OrderByDescending( ci => ci.ChildContentChannelItem.CreatedDateTime ).ToList();
                int ct = 0;
                for ( var k = 0; k < comments.Count(); k++ )
                {
                    if ( comments[k].ChildContentChannelItem.CreatedByPersonAliasId != p.PrimaryAlias.Id )
                    {
                        ct++;
                    }
                    else
                    {
                        break;
                    }
                }
                e.AttributeValues.Add( "CommentNotifications", ct.ToString() );
                return e;
            } ).ToList();
        }

        private List<ContentChannelItemBag> LoadByStatus( string status )
        {

            int? id = PageParameter( PageParameterKey.RequestId ).AsIntegerOrNull();
            ContentChannelItem item = new ContentChannelItem();
            List<ContentChannelItem> itemList = new List<ContentChannelItem>();
            IEnumerable<ContentChannelItem> items = null;
            RockContext context = new RockContext();
            AttributeValueService av_svc = new AttributeValueService( context );
            var p = GetCurrentPerson();
            items = new ContentChannelItemService( new RockContext() ).Queryable().Where( cci => cci.ContentChannelId == EventContentChannelId );
            items.First().LoadAttributes();
            List<string> statuses = status.Split( ',' ).ToList();

            IEnumerable<ContentChannelItem> filtered_items = null;
            string requestStatusAttrKey = GetAttributeValue( AttributeKey.RequestStatusAttrKey );
            var requestStatusAttr = items.First().Attributes[requestStatusAttrKey];

            var requestStatuses = av_svc.Queryable().Where( av => av.AttributeId == requestStatusAttr.Id && statuses.Contains( av.Value ) );
            filtered_items = items.Join( requestStatuses,
                    i => i.Id,
                    av => av.EntityId,
                    ( i, av ) => i
                );
            var results = filtered_items.OrderByDescending( i => i.ModifiedDateTime ).Select( cci =>
            {
                var bag = EventFormHelper.GetCommonContentChannelItemEntityBag( cci );
                bag.CreatedBy = cci.CreatedByPersonName;
                bag.ModifiedBy = cci.ModifiedByPersonName;
                bag.Id = cci.Id;
                cci.LoadAttributes();
                bag.LoadAttributesAndValuesForPublicView( cci, RequestContext.CurrentPerson );
                return bag;
            } ).ToList();
            results = results.Select( e =>
            {
                int? entityId = Rock.Utility.IdHasher.Instance.GetId( e.IdKey );
                var i = filtered_items.FirstOrDefault( il => il.Id == entityId );
                var comments = i.ChildItems.Where( ci => ci.ChildContentChannelItem.ContentChannelId == EventCommentsContentChannelId ).OrderByDescending( ci => ci.ChildContentChannelItem.CreatedDateTime ).ToList();
                int ct = 0;
                for ( var k = 0; k < comments.Count(); k++ )
                {
                    if ( comments[k].ChildContentChannelItem.CreatedByPersonAliasId != p.PrimaryAlias.Id )
                    {
                        ct++;
                    }
                    else
                    {
                        break;
                    }
                }
                e.AttributeValues.Add( "CommentNotifications", ct.ToString() );
                return e;
            } ).ToList();
            return results;
        }

        /// <summary>
        /// Return true/false is the current person a member of the given Security Role
        /// </summary>
        /// <returns></returns>
        private bool CheckSecurityRole( RockContext rockContext, string attrKey )
        {
            bool hasRole = false;
            Person p = GetCurrentPerson();
            Guid securityRoleGuid = Guid.Empty;
            //A role was configured and the current person is not null
            if ( Guid.TryParse( GetAttributeValue( attrKey ), out securityRoleGuid ) && p != null )
            {
                Rock.Model.Group securityRole = new GroupService( rockContext ).Get( securityRoleGuid );
                if ( securityRole.Members.Select( gm => gm.PersonId ).Contains( p.Id ) )
                {
                    hasRole = true;
                }
            }
            return hasRole;
        }

        private void SetProperties()
        {
            RockContext rockContext = new RockContext();
            Guid eventCCGuid = Guid.Empty;
            Guid eventDetailsCCGuid = Guid.Empty;
            Guid eventChangesCCGuid = Guid.Empty;
            Guid eventDetailsChangesCCGuid = Guid.Empty;
            Guid eventCommentsCCGuid = Guid.Empty;

            if ( Guid.TryParse( GetAttributeValue( AttributeKey.EventContentChannel ), out eventCCGuid ) )
            {
                ContentChannel cc = new ContentChannelService( rockContext ).Get( eventCCGuid );
                EventContentChannelId = cc.Id;
                EventContentChannelTypeId = cc.ContentChannelTypeId;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.EventDetailsContentChannel ), out eventDetailsCCGuid ) )
            {
                ContentChannel dCC = new ContentChannelService( rockContext ).Get( eventDetailsCCGuid );
                EventDetailsContentChannelId = dCC.Id;
                EventDetailsContentChannelTypeId = dCC.ContentChannelTypeId;

            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.EventChangesContentChannel ), out eventChangesCCGuid ) )
            {
                ContentChannel cc = new ContentChannelService( rockContext ).Get( eventChangesCCGuid );
                EventChangesContentChannelId = cc.Id;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.EventDetailsChangesContentChannel ), out eventDetailsChangesCCGuid ) )
            {
                ContentChannel dCC = new ContentChannelService( rockContext ).Get( eventDetailsChangesCCGuid );
                EventDetailsChangesContentChannelId = dCC.Id;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.EventCommentsContentChannel ), out eventCommentsCCGuid ) )
            {
                ContentChannel cCC = new ContentChannelService( rockContext ).Get( eventCommentsCCGuid );
                EventCommentsContentChannelId = cCC.Id;
            }

            Guid sspsGuid = Guid.Empty;
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.SupportServicesList ), out sspsGuid ) )
            {
                DefinedType sspDT = new DefinedTypeService( rockContext ).Get( sspsGuid );
                SupportServices = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == sspDT.Id ).ToList();
                SupportServices.LoadAttributes();
            }
        }

        private string LaunchWorkflow( int id, string action )
        {
            Dictionary<string, string> queryParams = new Dictionary<string, string>();
            Guid workflowGuid = Guid.Empty;
            if ( Guid.TryParse( GetAttributeValue( AttributeKey.RequestActionWorkflow ), out workflowGuid ) )
            {
                WorkflowType wt = new WorkflowTypeService( new RockContext() ).Get( workflowGuid );
                queryParams.Add( "WorkflowTypeId", wt.Id.ToString() );
                queryParams.Add( "Id", id.ToString() );
                queryParams.Add( "Action", action );
                return this.GetLinkedPageUrl( AttributeKey.WorkflowEntryPage, queryParams );
            }
            else
            {
                throw new Exception( "Unable to locate workflow type" );
            }
        }

        private List<Person> GetRequestUsers( ContentChannelItem item )
        {
            List<Person> users = new List<Person>();
            RockContext context = new RockContext();
            PersonService p_svc = new PersonService( context );
            string sharedWithAttrKey = GetAttributeValue( AttributeKey.SharedWithAttrKey );
            var sharedWithAttr = item.GetAttributeValue( sharedWithAttrKey );
            Guid? requestMinistry = item.GetAttributeValue( "Ministry" ).AsGuidOrNull();
            Guid? sharedRequestGroupTypeGuid = GetAttributeValue( AttributeKey.SharingGroupType ).AsGuidOrNull();
            if ( sharedRequestGroupTypeGuid.HasValue )
            {
                //Shared requests are configured, find any for the current user.
                var SharedRequestGT = new GroupTypeService( context ).Get( sharedRequestGroupTypeGuid.Value );
                var groups = new GroupService( context ).Queryable().Where( g => g.GroupTypeId == SharedRequestGT.Id );
                var groupMembers = new GroupMemberService( context ).Queryable().Where( gm => gm.PersonId == item.CreatedByPersonId && gm.GroupRole.Name == "Request Creator" );
                groups = from g in groups
                         join gm in groupMembers on g.Id equals gm.GroupId
                         select g;
                var grpList = groups.ToList();
                for ( int k = 0; k < grpList.Count(); k++ )
                {
                    var additionalEditors = grpList[k].Members.Where( gm => gm.GroupRole.Name == "Can Edit" ).ToList();
                    additionalEditors.LoadAttributes();
                    for ( int j = 0; j < additionalEditors.Count(); j++ )
                    {
                        List<Guid?> limitedToMinistryGuid = additionalEditors[j].GetAttributeValue( "Ministry" ).Split( ',' ).AsGuidOrNullList().Where( g => g.HasValue ).ToList();
                        if ( limitedToMinistryGuid.Any() )
                        {
                            if ( limitedToMinistryGuid.Contains( requestMinistry.Value ) )
                            {
                                users.Add( additionalEditors[j].Person );
                            }
                        }
                        else
                        {
                            users.Add( additionalEditors[j].Person );
                        }
                    }
                }
            }
            List<int?> sharedRequests = new List<int?>();
            if ( !String.IsNullOrEmpty( sharedWithAttr ) )
            {
                List<int> ids = sharedWithAttr.Split( ',' ).Select( i =>
                {
                    if ( !String.IsNullOrEmpty( i ) )
                    {
                        int id;
                        if ( Int32.TryParse( i, out id ) )
                        {
                            return id;
                        }
                    }
                    return 0;
                } ).ToList();
                for ( int k = 0; k < ids.Count(); k++ )
                {
                    if ( ids[k] > 0 )
                    {
                        users.Add( p_svc.Get( ids[k] ) );
                    }
                }
            }
            users.Add( item.CreatedByPersonAlias.Person );
            users = users.Distinct().ToList();
            return users;
        }

        private List<ContentChannelItemBag> GetConflicts( ContentChannelItem item, List<ContentChannelItem> events, int originalId = 0 )
        {
            item.LoadAttributes();
            events.LoadAttributes();
            List<ContentChannelItem> conflicts = new List<ContentChannelItem>();
            RockContext context = new RockContext();
            AttributeValueService avSvc = new AttributeValueService( context );
            ContentChannelItemService cciSvc = new ContentChannelItemService( context );
            List<ConflictData> eventDates = new List<ConflictData>();
            string isSameKey = GetAttributeValue( AttributeKey.IsSameAttrKey );
            string statusKey = GetAttributeValue( AttributeKey.RequestStatusAttrKey );
            string eventDatesKey = GetAttributeValue( AttributeKey.EventDatesAttrKey );
            string eventDateKey = GetAttributeValue( AttributeKey.DetailsEventDate );
            string startKey = GetAttributeValue( AttributeKey.StartDateTime );
            string endKey = GetAttributeValue( AttributeKey.EndDateTime );
            string startBufferKey = GetAttributeValue( AttributeKey.StartBuffer );
            string endBufferKey = GetAttributeValue( AttributeKey.EndBuffer );
            string roomKey = GetAttributeValue( AttributeKey.Rooms );
            for ( int k = 0; k < events.Count(); k++ )
            {
                List<string> dates = item.GetAttributeValue( eventDatesKey ).Split( ',' ).ToList();
                if ( !String.IsNullOrEmpty( events[k].GetAttributeValue( eventDateKey ) ) )
                {
                    dates = new List<string>() { events[k].GetAttributeValue( eventDateKey ) };
                }
                for ( int i = 0; i < dates.Count(); i++ )
                {
                    ConflictData d = new ConflictData() { range = new DateRange() };
                    string formattedDate = DateTime.Parse( dates[i] ).ToString( "yyyy-MM-dd" );
                    d.range.Start = DateTime.Parse( $"{formattedDate} {events[k].GetAttributeValue( startKey )}" );
                    d.range.End = DateTime.Parse( $"{formattedDate} {events[k].GetAttributeValue( endKey )}" ).AddMinutes( -1 );
                    var startBuffer = events[k].GetAttributeValue( startBufferKey );
                    if ( !String.IsNullOrEmpty( startBuffer ) )
                    {
                        int buffer = Int32.Parse( startBuffer );
                        d.range.Start = d.range.Start.Value.AddMinutes( buffer * -1 );
                    }
                    var endBuffer = events[k].GetAttributeValue( endBufferKey );
                    if ( !String.IsNullOrEmpty( endBuffer ) )
                    {
                        int buffer = Int32.Parse( endBuffer );
                        d.range.End = d.range.End.Value.AddMinutes( buffer );
                    }
                    d.rooms = events[k].GetAttributeValue( roomKey );
                    //Only care about events we have rooms, dates, and times for
                    if ( !String.IsNullOrEmpty( events[k].GetAttributeValue( startKey ) ) && !String.IsNullOrEmpty( events[k].GetAttributeValue( endKey ) ) && !String.IsNullOrEmpty( events[k].GetAttributeValue( roomKey ) ) )
                    {
                        eventDates.Add( d );
                    }
                }
            }
            var z = 7;
            for ( int i = 0; i < eventDates.Count(); i++ )
            {
                string dateCompareVal = eventDates[i].range.Start.Value.ToString( "yyyy-MM-dd" );
                var items = cciSvc.Queryable().Where( cci => cci.ContentChannelId == EventContentChannelId && cci.Id != item.Id && cci.Id != originalId ).OrderBy( cci => cci.Title );
                //Requests that are on the calendar
                var statusAttr = item.Attributes[statusKey];
                var statusValues = avSvc.Queryable().Where( av => av.AttributeId == statusAttr.Id && ( av.Value != "Draft" && av.Value != "Submitted" && av.Value != "Denied" && !av.Value.Contains( "Cancelled" ) ) );
                items = items.Join( statusValues,
                    itm => itm.Id,
                    av => av.EntityId,
                    ( itm, av ) => itm
                ).OrderBy( cci => cci.Title );
                var eventDetails = items.SelectMany( itm => itm.ChildItems.Where( ccia => ccia.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ) ).Select( itm => itm.ChildContentChannelItem );
                //Filter items to isSame, others will be in the eventDetails list
                var isSameAttr = item.Attributes[isSameKey];
                var isSameValues = avSvc.Queryable().Where( av => av.AttributeId == isSameAttr.Id && av.Value == "True" );
                items = items.Join( isSameValues,
                    itm => itm.Id,
                    av => av.EntityId,
                    ( itm, av ) => itm
                ).OrderBy( cci => cci.Title );
                //Events on same date
                var eventAttr = events[0].Attributes[eventDateKey];
                var eventDateAttr = item.Attributes[eventDatesKey];
                //When events are edited through Content Channel UI they can get the Event Date format changed which no longer matches yyyy-MM-dd
                var eventDateValues = avSvc.Queryable().Where( av => av.AttributeId == eventAttr.Id && av.Value.Substring( 0, 10 ) == dateCompareVal );
                var eventDatesValues = avSvc.Queryable().Where( av => av.AttributeId == eventDateAttr.Id && av.Value.Contains( dateCompareVal ) );
                eventDetails = eventDetails.Join( eventDateValues,
                    itm => itm.Id,
                    av => av.EntityId,
                    ( itm, av ) => itm
                );
                var eventDetailConflicts = eventDetails.ToList();
                items = items.Join( eventDatesValues,
                    itm => itm.Id,
                    av => av.EntityId,
                    ( itm, av ) => itm
                ).OrderBy( cci => cci.Title );
                var itemConflicts = items.ToList();
                var ccItems = items.Select( itm => itm.ChildItems.FirstOrDefault( ccia => ccia.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).ChildContentChannelItem ).ToList();
                ccItems.AddRange( eventDetails );
                var ccItemConflicts = ccItems.ToList();
                var roomAttr = events[0].Attributes[roomKey];
                //Events with overlapping rooms
                var roomValues = avSvc.Queryable().Where( av => av.AttributeId == roomAttr.Id ).ToList().Where( av =>
                {
                    if ( av.AttributeId == roomAttr.Id )
                    {
                        var intersection = av.Value.Split( ',' ).Intersect( eventDates[i].rooms.Split( ',' ) );
                        if ( intersection.Count() > 0 )
                        {
                            return true;
                        }
                    }
                    return false;
                } );
                ccItems = ccItems.Join( roomValues,
                    itm => itm.Id,
                    av => av.EntityId,
                    ( itm, av ) => itm
                ).Distinct().ToList();
                //Check Times overlap
                ccItems.LoadAttributes();
                ccItems = ccItems.Where( itm =>
                {
                    DateRange r = new DateRange();
                    r.Start = DateTime.Parse( $"{dateCompareVal} {itm.GetAttributeValue( "StartTime" )}" );
                    r.End = DateTime.Parse( $"{dateCompareVal} {itm.GetAttributeValue( "EndTime" )}" ).AddMinutes( -1 );
                    var startBuffer = itm.GetAttributeValue( startBufferKey );
                    var endBuffer = itm.GetAttributeValue( endBufferKey );
                    if ( !String.IsNullOrEmpty( startBuffer ) )
                    {
                        int buffer = Int32.Parse( startBuffer );
                        r.Start = r.Start.Value.AddMinutes( buffer * -1 );
                    }
                    if ( !String.IsNullOrEmpty( endBuffer ) )
                    {
                        int buffer = Int32.Parse( endBuffer );
                        r.End = r.End.Value.AddMinutes( buffer );
                    }
                    if ( eventDates[i].range.Start.Value < r.End.Value && eventDates[i].range.End.Value > r.Start.Value )
                    {
                        return true;
                    }
                    return false;
                } ).ToList();
                conflicts.AddRange( ccItems );
            }
            var y = 7;
            return conflicts.Distinct().Select( c =>
            {
                var x = EventFormHelper.GetCommonContentChannelItemEntityBag( c );
                c.LoadAttributes();
                x.LoadAttributesAndValuesForPublicView( c, RequestContext.CurrentPerson );
                var parent = c.ParentItems.FirstOrDefault();
                if ( parent != null )
                {
                    parent.ContentChannelItem.LoadAttributes();
                    x.AttributeValues.Add( eventDatesKey, parent.ContentChannelItem.GetAttributeValue( eventDatesKey ) );
                    x.AttributeValues.Add( "ParentId", parent.ContentChannelItem.IdKey );
                }
                return x;
            } ).ToList();
        }

        /// <summary>
        /// Notify users of new comment
        /// </summary>
        /// <param name="comment">The comment that was added</param>
        /// <param name="item">The request</param>
        /// <param name="tags">Specific tags</param>
        private void CommentNotification( ContentChannelItem comment, ContentChannelItem item, List<string> tags )
        {
            RockContext context = new RockContext();
            Person p = GetCurrentPerson();
            GlobalAttributesCache attributesCache = GlobalAttributesCache.Get();
            string url = "";
            string subject = "";
            string message = "";
            Dictionary<string, string> queryParams = new Dictionary<string, string>();
            string baseUrl = attributesCache.GetValue( "InternalApplicationRoot" );

            var header = attributesCache.GetValue( "EmailHeader" );
            var footer = attributesCache.GetValue( "EmailFooter" );
            RockEmailMessage email = new RockEmailMessage();
            EventFormShared helper = new EventFormShared();

            //Add Recipients
            if ( tags.Contains( "Ministry" ) )
            {
                //Notify the ministry about the comment
                url = this.GetLinkedPageUrl( AttributeKey.UserDashboard, queryParams );
                subject = p.FullName + " Has Added a Comment to " + item.Title;
                message = "<p>This comment has been added to your request, " + item.Title + "</p>" +
                    "<blockquote>" + comment.Content + "</blockquote><br/>" +
                    "<p style='width: 100%; text-align: center;'><a href = '" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style = 'background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;' > Open Request </a></p>" +
                    "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin and Support Service Providers.</i></p>";
                message = header + message + footer;

                List<Person> users = helper.GetRequestUsers( item, GetAttributeValue( AttributeKey.SharedWithAttrKey ), GetAttributeValue( AttributeKey.SharingGroupType ).AsGuidOrNull() ).Where( u => u.Id != p.Id ).ToList();

                if ( users.Count() > 0 )
                {
                    helper.SendNotification( subject, message, users );
                }
            }

            //Admin or SSP Notifications
            subject = p.FullName + " Has Added a Comment to " + item.Title;
            foreach ( string tag in tags )
            {
                var roleDetails = SupportServices.FirstOrDefault( dv => dv.Value == tag );
                if ( roleDetails != null )
                {
                    Page dashboard = new PageService( new RockContext() ).Get( roleDetails.GetAttributeValue( "DashboardPage" ).AsGuid() );
                    Web.PageReference pageReference = new Rock.Web.PageReference( dashboard.Id );
                    url = pageReference.BuildRouteURL( queryParams );
                    if ( String.IsNullOrEmpty( url ) )
                    {
                        url = pageReference.Route;
                    }

                    message = "<p>This comment has been added to " + p.FullName + "'s request, " + item.Title + "</p>" +
                        "<blockquote>" + comment.Content + "</blockquote><br/>" +
                        "<p style='width: 100%; text-align: center;'><a href = '" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style = 'background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;' > Open Request </a></p>";
                    message += "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin and Support Service Providers.</i></p>";
                    message = header + message + footer;
                    var x = roleDetails.GetAttributeValue( "SecurityRole" );
                    List<Person> users = helper.GetAdminUsers( roleDetails.GetAttributeValue( "SecurityRole" ).AsGuid().ToString() ).Where( u => u.Id != p.Id ).ToList();
                    users.Remove( p );

                    if ( users.Count() > 0 )
                    {
                        helper.SendNotification( subject, message, users );
                    }
                }
            }
        }

        private void StatusChangeNotification( ContentChannelItem item, string status )
        {
            RockContext context = new RockContext();
            Person p = GetCurrentPerson();
            GlobalAttributesCache attributesCache = GlobalAttributesCache.Get();
            string url;
            string baseUrl = attributesCache.GetValue( "InternalApplicationRoot" );
            Dictionary<string, string> udqueryParams = new Dictionary<string, string>();
            udqueryParams.Add( "Id", item.Id.ToString() );
            url = this.GetLinkedPageUrl( AttributeKey.UserDashboard, udqueryParams );
            string subject = p.FullName + " Has Changed the Status of " + item.Title;
            string message = "<p>Your request has been marked: " + status + ".</p><br/>" +
                "<p style='width: 100%; text-align: center;'><a href = '" + baseUrl + url + "' style = 'background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;' > Open Request </a></p>";
            if ( status == "Proposed Changes Denied" )
            {
                subject = "Proposed Changes for " + item.Title + " have been Denied";
                message = "<p>We regret to inform you the changes you have requested to your event request have been denied.</p> <br/>" +
                "<p>Please select one of the following options for your request. You can...</p>" +
                "<ul>" +
                    "<li> Continue with the originally approved request </li>" +
                    "<li> Cancel your request entirely </li>" +
                "</ul>" +
                "<table>" +
                    "<tr>" +
                        "<td style='text-align: center;'>" +
                            "<a href='" + baseUrl + url + "&Action=Original' style='background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;'>Use Original</a>" +
                        "</td>" +
                        "<td style='text-align: center;'>" +
                            "<a href='" + baseUrl + url + "&Action=Cancelled' style='background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;'>Cancel Request </a>" +
                        "</td>" +
                    "</tr>" +
                "</table>";
            }
            message += "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin.</i></p>";
            var header = attributesCache.GetValue( "EmailHeader" );
            var footer = attributesCache.GetValue( "EmailFooter" );
            message = header + message + footer;
            RockEmailMessage email = new RockEmailMessage();
            var users = GetRequestUsers( item );
            users.Remove( p );
            for ( int i = 0; i < users.Count(); i++ )
            {
                RockEmailMessageRecipient recipient = new RockEmailMessageRecipient( users[i], new Dictionary<string, object>() );
                email.AddRecipient( recipient );
            }
            email.Subject = subject;
            email.Message = message;
            email.FromEmail = "system@thecrossingchurch.com";
            email.FromName = "The Crossing System";
            email.CreateCommunicationRecord = true;
            var output = email.Send();
        }

        private void PartialApprovalNotifications( ContentChannelItem item, List<string> approved, List<string> denied, List<EventPartialApproval> events, string notes )
        {
            RockContext context = new RockContext();
            Person p = GetCurrentPerson();
            GlobalAttributesCache attributesCache = GlobalAttributesCache.Get();
            string url;
            string baseUrl = attributesCache.GetValue( "InternalApplicationRoot" );
            Dictionary<string, string> queryParams = new Dictionary<string, string>();
            url = this.GetLinkedPageUrl( AttributeKey.UserDashboard, queryParams );
            item.LoadAttributes();
            item.ChildItems.Select( ccia => ccia.ChildContentChannelItem ).ToList().LoadAttributes();

            EventFormShared helper = new EventFormShared();
            helper.InitializeEventFormHelper( EventContentChannelId, EventDetailsContentChannelId, EventChangesContentChannelId, EventDetailsChangesContentChannelId, "RoomSetUp", "DiscountCodes", "OpsInventory", "AdditionalRegistrationQuestions" );

            string subject = "Some of Your Changes Have Been Approved for " + item.Title;
            string message = "";
            if ( !String.IsNullOrEmpty( notes ) )
            {
                message = notes + "<br/>";
            }
            message += "Please see below which modifications have been approved or denied:<br/>";
            message += "<strong>Approved Modifications</strong><br/>";
            message += "<ul>";
            for ( int i = 0; i < approved.Count(); i++ )
            {
                if ( approved[i] != "Title" )
                {
                    message += "<li>" + item.Attributes[approved[i]].Name + "</li>";
                }
            }
            if ( events.Count() == 1 )
            {
                var e = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId );
                if ( e != null )
                {
                    for ( int i = 0; i < events[0].approvedAttrs.Count(); i++ )
                    {
                        message += "<li>" + e.ChildContentChannelItem.Attributes[events[0].approvedAttrs[i]].Name + "</li>";
                    }
                }
            }
            message += "</ul>";
            message += "<strong>Denied Modifications</strong><br/>";
            message += "<ul>";
            for ( int i = 0; i < denied.Count(); i++ )
            {
                if ( denied[i] != "Title" )
                {
                    message += "<li>" + item.Attributes[denied[i]].Name + "</li>";
                }
            }
            if ( events.Count() == 1 )
            {
                var e = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId );
                if ( e != null )
                {
                    for ( int i = 0; i < events[0].deniedAttrs.Count(); i++ )
                    {
                        message += "<li>" + e.ChildContentChannelItem.Attributes[events[0].deniedAttrs[i]].Name + "</li>";
                    }
                }
            }
            message += "</ul>";
            if ( events.Count() > 1 )
            {
                for ( int i = 0; i < events.Count(); i++ )
                {
                    var e = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.IdKey == events[i].eventidKey );
                    if ( e != null )
                    {
                        //e.ChildContentChannelItem.LoadAttributes();
                        message += "<strong>Approved Modifications for " + DateTime.Parse( e.GetAttributeValue( "EventDate" ) ).ToString( "MM/dd/yyyy" ) + "</strong><br/>";
                        message += "<ul>";
                        for ( int k = 0; i < events[i].approvedAttrs.Count(); k++ )
                        {
                            message += "<li>" + e.ChildContentChannelItem.Attributes[events[i].approvedAttrs[k]].Name + "</li>";
                        }
                        message += "</ul>";
                        message += "<strong>Denied Modifications for " + DateTime.Parse( e.GetAttributeValue( "EventDate" ) ).ToString( "MM/dd/yyyy" ) + "</strong><br/>";
                        message += "<ul>";
                        for ( int k = 0; i < events[i].deniedAttrs.Count(); k++ )
                        {
                            message += "<li>" + e.ChildContentChannelItem.Attributes[events[i].deniedAttrs[k]].Name + "</li>";
                        }
                        message += "</ul>";
                    }
                }
            }

            message += "<strong>Here is the Current State of your Request</strong><br/>";
            var details = item.ChildItems.Select( ccia => ccia.ChildContentChannelItem ).Where( cci => cci.ContentChannelId == EventDetailsContentChannelId ).ToList();
            message += helper.GetRequestDetails( item, details );

            message +=
                "<table style='width: 100%;'>" +
                    "<tr>" +
                        "<td></td>" +
                        "<td style='text-align:center;'>" +
                            "<a href='" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style='background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;'>View Updated Event</a>" +
                        "</td>" +
                        "<td style='text-align:center;'>" +
                            "<a href='" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style='background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;'>Continue Modifying</a>" +
                        "</td>" +
                        "<td></td>" +
                    "</tr>" +
                "</table>";
            message += "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin.</i></p>";
            var header = attributesCache.GetValue( "EmailHeader" );
            var footer = attributesCache.GetValue( "EmailFooter" );
            message = header + message + footer;
            RockEmailMessage email = new RockEmailMessage();
            var users = GetRequestUsers( item );
            for ( int i = 0; i < users.Count(); i++ )
            {
                RockEmailMessageRecipient recipient = new RockEmailMessageRecipient( users[i], new Dictionary<string, object>() );
                email.AddRecipient( recipient );
            }
            email.Subject = subject;
            email.Message = message;
            email.FromEmail = "system@thecrossingchurch.com";
            email.FromName = "The Crossing System";
            email.CreateCommunicationRecord = true;
            var output = email.Send();
        }

        #endregion Helpers

        #region Classes
        public class DashboardViewModel
        {
            public List<ContentChannelItemBag> events { get; set; }
            public List<ContentChannelItemBag> submittedEvents { get; set; }
            public List<ContentChannelItemBag> changedEvents { get; set; }
            public List<ContentChannelItemBag> inprogressEvents { get; set; }
            public bool isEventAdmin { get; set; }
            public bool isRoomAdmin { get; set; }
            public List<DefinedValue> locations { get; set; }
            public List<Rock.Model.DefinedValue> ministries { get; set; }
            public List<Rock.Model.DefinedValue> budgetLines { get; set; }
            public List<Rock.Model.DefinedValue> drinks { get; set; }
            public List<Rock.Model.DefinedValue> inventory { get; set; }
            public AttributeBag requestStatus { get; set; }
            public AttributeBag requestType { get; set; }
            public string workflowURL { get; set; }
            public List<string> defaultStatuses { get; set; }
            public List<Person> users { get; set; }
            public int eventDetailsCCId { get; set; }
            public int commentsCCId { get; set; }
        }

        public class GetRequestResponse
        {
            public ContentChannelItemBag request { get; set; }
            public ContentChannelItemBag requestPendingChanges { get; set; }
            public List<Comment> comments { get; set; }
            public List<Details> details { get; set; }
            public PersonBag createdBy { get; set; }
            public PersonBag modifiedBy { get; set; }
            public List<ContentChannelItemBag> conflicts { get; set; }
            public List<ContentChannelItemBag> changesConflicts { get; set; }
        }

        public class Details
        {
            public ContentChannelItemBag detail { get; set; }
            public ContentChannelItemBag detailPendingChanges { get; set; }
        }

        public class EventPartialApproval
        {
            public string eventidKey { get; set; }
            public List<string> approvedAttrs { get; set; }
            public List<string> deniedAttrs { get; set; }
        }

        public class ConflictData
        {
            public DateRange range { get; set; }
            public string rooms { get; set; }
        }

        public class BufferData
        {
            public string idKey { get; set; }
            public string start { get; set; }
            public string end { get; set; }
        }

        public class RequestGridView
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public DateTime SubmittedOn { get; set; }
            public DateTime ModifiedDateTime { get; set; }
            public int CreatedByPersonAliasId { get; set; }
            public string CreatedBy { get; set; }
            public int ModifiedByPersonAliasId { get; set; }
            public string ModifiedBy { get; set; }
            public string Ministry { get; set; }
            public string Status { get; set; }
            public string Resources { get; set; }
            public string EventDates { get; set; }
            public string IsValid { get; set; }
            public int? UnreadComments { get; set; }
        }
        #endregion
    }
}
