using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;

using OpenXmlPowerTools;

using Rock.Attribute;
using Rock.Blocks.Plugins.EventForm;
using Rock.Blocks.Plugins.ViewModels;
using Rock.Communication;
using Rock.Data;
using Rock.Model;
using Rock.Web;
using Rock.Web.Cache;

using static Rock.Blocks.Plugins.EventDashboard.AdminDashboard;

namespace Rock.Blocks.Plugins.EventDashboard.ServiceProviderDashboards
{
    #region Block Attributes
    [ContentChannelField( "Event Content Channel", key: AttributeKeyBase.EventContentChannel, category: "General", required: true, order: 0 )]
    [ContentChannelField( "Event Details Content Channel", key: AttributeKeyBase.EventDetailsContentChannel, category: "General", required: true, order: 1 )]
    [ContentChannelField( "Event Changes Content Channel", key: AttributeKeyBase.EventChangesContentChannel, category: "General", required: true, order: 2 )]
    [ContentChannelField( "Event Details Changes Content Channel", key: AttributeKeyBase.EventDetailsChangesContentChannel, category: "General", required: true, order: 3 )]
    [ContentChannelField( "Event Comments Content Channel", key: AttributeKeyBase.EventCommentsContentChannel, category: "General", required: true, order: 4 )]

    [SecurityRoleField( "Service Provider Role", key: AttributeKeyBase.ProviderRole, category: "Security", required: true, order: 0 )]
    [SecurityRoleField( "Event Request Admin", key: AttributeKeyBase.EventAdminRole, category: "Security", required: true, order: 1 )]
    [SecurityRoleField( "Room Request Admin", key: AttributeKeyBase.RoomAdminRole, category: "Security", required: true, order: 2 )]
    [CategoryField( "Editable Cateogires", key: AttributeKeyBase.EditCategories, allowMultiple: true, entityTypeName: "Rock.Model.Attribute", entityTypeQualifierColumn: "EntityTypeId", entityTypeQualifierValue: "208", category: "Security", required: true, order: 3 )]
    [CategoryField( "Read Only Cateogires", key: AttributeKeyBase.ViewCategories, allowMultiple: true, entityTypeName: "Rock.Model.Attribute", entityTypeQualifierColumn: "EntityTypeId", entityTypeQualifierValue: "208", category: "Security", required: true, order: 4 )]
    [DefinedTypeField( "Support Services Defined Type", key: AttributeKeyBase.SupportServicesList, category: "Security", required: true, order: 5 )]

    [GroupTypeField( "Shared Event Group Type", "Group Type of groups that allow for seeing shared requests", false, "", "Sharing", 0, AttributeKeyBase.SharingGroupType )]
    [TextField( "Shared With Attribut Key", category: "Sharing", order: 1, key: AttributeKeyBase.SharedWithAttrKey )]

    [LinkedPage( "User Dashboard", key: AttributeKeyBase.UserDashboardPage, category: "Pages", required: true, order: 0 )]
    [LinkedPage( "Admin Dashboard", key: AttributeKeyBase.AdminDashboardPage, category: "Pages", required: true, order: 1 )]
    #endregion
    public abstract class ServiceProviderDashboard : RockBlockType
    {
        #region Keys
        /// <summary>
        /// Attribute Key
        /// </summary>
        protected partial class AttributeKeyBase
        {
            public const string EventContentChannel = "EventContentChannel";
            public const string EventChangesContentChannel = "EventChangesContentChannel";
            public const string EventDetailsContentChannel = "EventDetailsContentChannel";
            public const string EventDetailsChangesContentChannel = "EventDetailsChangesContentChannel";
            public const string EventCommentsContentChannel = "EventCommentsContentChannel";
            public const string SupportServiceApprovalAttr = "SupportServiceApprovalAttr";

            public const string LocationList = "LocationList";
            public const string MinistryList = "MinistryList";

            public const string ProviderRole = "ProviderRole";
            public const string EventAdminRole = "EventAdminRole";
            public const string RoomAdminRole = "RoomAdminRole";
            public const string EditCategories = "EditCategories";
            public const string ViewCategories = "ViewCategories";
            public const string SupportServicesList = "SupportServicesList";

            public const string SharingGroupType = "SharingGroupType";
            public const string SharedWithAttrKey = "SharedWithAttrKey";

            public const string UserDashboardPage = "UserDashboardPage";
            public const string AdminDashboardPage = "AdminDashboardPage";
        }

        /// <summary>
        /// Page Parameter
        /// </summary>
        private static class PageParameterKey
        {
            public const string RequestId = "Id";
        }
        #endregion

        #region Properties
        protected ObsidianPluginsShared PluginHelper = new ObsidianPluginsShared();
        protected EventFormShared EventFormHelper = new EventFormShared();
        protected int EventContentChannelId { get; set; }
        protected int EventContentChannelTypeId { get; set; }
        protected int EventDetailsContentChannelId { get; set; }
        protected int EventDetailsContentChannelTypeId { get; set; }
        protected int EventChangesContentChannelId { get; set; }
        protected int EventDetailsChangesContentChannelId { get; set; }
        protected int EventCommentsContentChannelId { get; set; }
        protected AttributeCache ministryAttr { get; set; }
        protected List<Category> EditCategories { get; set; }
        protected List<Category> ViewCategories { get; set; }
        protected List<AttributeCache> VisibleAttributes { get; set; }
        protected List<AttributeCache> EditableAttributes { get; set; }
        protected List<DefinedValue> SupportServices { get; set; }
        #endregion

        #region Obsidian Block Type Overrides
        /// <summary>
        /// Gets the property values that will be sent to the browser.
        /// </summary>
        /// <returns>
        /// A collection of string/object pairs.
        /// </returns>
        public override object GetObsidianBlockInitialization()
        {
            ProviderViewModel viewModel = new ProviderViewModel();
            RockContext rockContext = new RockContext();
            SetProperties();

            if ( EventContentChannelId > 0 && EventDetailsContentChannelId > 0 && EventChangesContentChannelId > 0 && EventDetailsChangesContentChannelId > 0 )
            {
                //Lists
                Guid locationGuid = Guid.Empty;
                Guid ministryGuid = Guid.Empty;
                var p = GetCurrentPerson();
                if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.LocationList ), out locationGuid ) )
                {
                    DefinedType locationDT = new DefinedTypeService( rockContext ).Get( locationGuid );
                    var locs = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == locationDT.Id ).ToList();
                    locs.LoadAttributes();
                    viewModel.locations = locs;

                    string templateIdVal;
                    int templateid;
                    var setUpAttr = viewModel.locations.First().Attributes["StandardSetUp"];
                    setUpAttr.ConfigurationValues.TryGetValue( "attributematrixtemplate", out templateIdVal );
                    if ( !String.IsNullOrEmpty( templateIdVal ) )
                    {
                        if ( Int32.TryParse( templateIdVal, out templateid ) )
                        {
                            var guids = viewModel.locations.Select( l => l.AttributeValues["StandardSetUp"].Value ).ToList();
                            AttributeMatrixService am_svc = new AttributeMatrixService( rockContext );
                            var ams = am_svc.Queryable().Where( am => am.AttributeMatrixTemplateId == templateid && guids.Contains( am.Guid.ToString() ) );
                            var amis = ams.SelectMany( am => am.AttributeMatrixItems ).ToList();
                            amis.LoadAttributes();
                            viewModel.locationSetupMatrix = ams.ToList();
                            viewModel.locationSetupMatrixItem = amis.ToList();
                        }
                    }
                }
                if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.MinistryList ), out ministryGuid ) )
                {
                    DefinedType ministryDT = new DefinedTypeService( rockContext ).Get( ministryGuid );
                    var min = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == ministryDT.Id ).ToList();
                    min.LoadAttributes();
                    viewModel.ministries = min.ToList();
                }
                viewModel.editCategories = EditCategories;
                viewModel.viewCategories = ViewCategories;
            }
            return viewModel;
        }

        #endregion Obsidian Block Type Overrides

        #region Block Actions
        /// <summary>
        /// Load the details of the specific request
        /// </summary>
        /// <param name="id">The request to load</param>
        /// <returns></returns>
        [BlockAction]
        public BlockActionResult GetRequestDetails( string id )
        {
            try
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

                response.request = PluginHelper.GetCommonContentChannelItemEntityBag( item );
                response.request.CreatedBy = item.CreatedByPersonName;
                response.request.ModifiedBy = item.ModifiedByPersonName;
                response.request.Id = item.Id;

                //Only Load Attributes Visible to the Provider
                Rock.Attribute.Helper.LoadAttributes( item, context, VisibleAttributes );
                response.request.LoadAttributesAndValuesForPublicView( item, RequestContext.CurrentPerson );

                // Get Permissions
                var auth = CheckRequestPermissions( item );
                if ( !auth.CanView )
                {
                    return ActionBadRequest( "You do not have permission to view this request." );
                }
                response.request.CanEdit = auth.CanEdit;

                var requestChanges = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId ).FirstOrDefault();
                if ( requestChanges != null )
                {
                    response.requestChanges = PluginHelper.GetCommonContentChannelItemEntityBag( requestChanges.ChildContentChannelItem );
                    Rock.Attribute.Helper.LoadAttributes( requestChanges.ChildContentChannelItem, context, VisibleAttributes );
                    response.requestChanges.LoadAttributesAndValuesForPublicEdit( requestChanges.ChildContentChannelItem, RequestContext.CurrentPerson, false );
                }

                var details = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).Select( i => i.ChildContentChannelItem ).ToList();
                response.details = details.Select( i =>
                {
                    var detail = new Details() { detail = PluginHelper.GetCommonContentChannelItemEntityBag( i ) };
                    Rock.Attribute.Helper.LoadAttributes( i, context, VisibleAttributes );
                    detail.detail.LoadAttributesAndValuesForPublicEdit( i, RequestContext.CurrentPerson, false );
                    return detail;
                } ).ToList();
                for ( int i = 0; i < details.Count(); i++ )
                {
                    var detailChanges = details[i].ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                    if ( detailChanges != null )
                    {
                        response.details[i].detailChanges = PluginHelper.GetCommonContentChannelItemEntityBag( detailChanges.ChildContentChannelItem );
                        Rock.Attribute.Helper.LoadAttributes( detailChanges.ChildContentChannelItem, context, VisibleAttributes );
                        response.details[i].detailChanges.LoadAttributesAndValuesForPublicEdit( detailChanges.ChildContentChannelItem, RequestContext.CurrentPerson, false );
                    }
                }

                response.comments = item.ChildItems.Where( i => i.ChildContentChannelItem.ContentChannelId == EventCommentsContentChannelId ).Select( ci =>
                {
                    var comment = new Comment { comment = PluginHelper.GetCommonContentChannelItemEntityBag( ci.ChildContentChannelItem ), createdBy = ci.ChildContentChannelItem.CreatedByPersonName };
                    ci.ChildContentChannelItem.LoadAttributes();
                    comment.comment.LoadAttributesAndValuesForPublicView( ci.ChildContentChannelItem, RequestContext.CurrentPerson );
                    return comment;
                } ).ToList();
                response.createdBy = PluginHelper.GetCommonPersonEntityBag( item.CreatedByPersonAlias.Person );
                response.modifiedBy = PluginHelper.GetCommonPersonEntityBag( item.ModifiedByPersonAlias.Person );

                return ActionOk( response );
            }
            catch ( Exception ex )
            {
                return ActionBadRequest( ex.Message );
            }
        }

        /// <summary>
        /// Edit the details of the specific request
        /// </summary>
        /// <param name="id">The request to modify</param>
        /// <returns></returns>
        [BlockAction]
        public BlockActionResult EditRequest( string id, ContentChannelItemBag viewModel, List<ContentChannelItemBag> events )
        {
            try
            {
                SetProperties();
                var p = GetCurrentPerson();
                RockContext rockContext = new RockContext();
                ContentChannelItemService cci_svc = new ContentChannelItemService( rockContext );
                ContentChannelItemAssociationService ccia_svc = new ContentChannelItemAssociationService( rockContext );
                ContentChannelItem item = cci_svc.Get( id );
                List<ContentChannelItem> details = item.ChildItems.Where( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsContentChannelId ).Select( ci => ci.ChildContentChannelItem ).ToList();
                List<string> editCategoryNames = EditCategories.Select( cat => cat.Name ).ToList();

                ContentChannelItem changes = FromViewModel( viewModel, false, rockContext );

                //Update that our admin has made a change to this request
                item.ModifiedByPersonAliasId = p.PrimaryAliasId;
                item.ModifiedDateTime = RockDateTime.Now;

                //Limit to the Attributes the SSP has access to edit so they cannot approve/deny changes to another service
                Helper.LoadAttributes( item, rockContext, EditableAttributes );
                foreach ( var attr in item.Attributes )
                {
                    item.SetAttributeValue( attr.Key, changes.GetAttributeValue( attr.Key ) );
                }
                item.SaveAttributeValues();

                for ( var i = 0; i < details.Count(); i++ )
                {
                    ContentChannelItem detailChanges = FromViewModel( events[i], false, rockContext );
                    Helper.LoadAttributes( details[i], rockContext, EditableAttributes );

                    foreach ( var attr in details[i].Attributes )
                    {
                        details[i].SetAttributeValue( attr.Key, detailChanges.GetAttributeValue( attr.Key ) );
                    }
                    details[i].SaveAttributeValues();
                }

                return ActionOk( item.Title + " has been updated." );
            }
            catch ( Exception ex )
            {
                return ActionBadRequest( ex.Message );
            }
        }

        /// <summary>
        /// Method to resolve changes requested by the ministry to the support service
        /// </summary>
        /// <param name="id">The id of the Event Request</param>
        /// <param name="approved">The list of attribute keys for approved changes</param>
        /// <param name="denied">The list of attribute keys for denied changes</param>
        /// <param name="events">The occurrence specific details</param>
        /// <param name="notes">Custom message to send to the ministry with the notification</param>
        /// <returns></returns>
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
                List<string> editCategoryNames = EditCategories.Select( cat => cat.Name ).ToList();

                //Update that our admin has made a change to this request
                item.ModifiedByPersonAliasId = p.PrimaryAliasId;
                item.ModifiedDateTime = RockDateTime.Now;
                List<string> validApproved = approved;
                List<string> validDenied = denied;

                if ( approved.Count() > 0 || denied.Count() > 0 )
                {
                    //Limit to the Attributes the SSP has access to edit so they cannot approve/deny changes to another service
                    Helper.LoadAttributes( item, rockContext, EditableAttributes );
                    Helper.LoadAttributes( changes, rockContext, EditableAttributes );

                    //Request Approved Changes
                    for ( var i = 0; i < approved.Count(); i++ )
                    {
                        if ( item.Attributes.ContainsKey( approved[i] ) )
                        {
                            item.SetAttributeValue( approved[i], changes.GetAttributeValue( approved[i] ) );
                            validApproved.Add( item.Attributes[approved[i]].Name );
                        }
                    }
                    for ( var i = 0; i < denied.Count(); i++ )
                    {
                        if ( item.Attributes.ContainsKey( denied[i] ) )
                        {
                            //Filter the list of denied changes to ones relevant to the support service before notifying the ministry
                            changes.SetAttributeValue( denied[i], item.GetAttributeValue( denied[i] ) );
                            validDenied.Add( item.Attributes[denied[i]].Name );
                        }

                    }

                    item.SaveAttributeValues();
                    //Update value to match so it doesn't show as a pending conflict anymore
                    changes.SaveAttributeValues();
                }

                //Event Details Approved Changes
                for ( var i = 0; i < details.Count(); i++ )
                {
                    var eventChanges = events.FirstOrDefault( e => e.eventidKey == details[i].IdKey );
                    var detailChangesAssoc = details[i].ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                    var detailChanges = detailChangesAssoc.ChildContentChannelItem;

                    //Limit to the Attributes the SSP has access to edit so they cannot approve/deny changes to another service
                    Helper.LoadAttributes( details, rockContext, EditableAttributes );
                    if ( eventChanges != null )
                    {
                        Helper.LoadAttributes( detailChanges, rockContext, EditableAttributes );
                        for ( var k = 0; k < eventChanges.approvedAttrs.Count(); k++ )
                        {
                            if ( details[i].Attributes.ContainsKey( eventChanges.approvedAttrs[k] ) )
                            {
                                details[i].SetAttributeValue( eventChanges.approvedAttrs[k], detailChanges.GetAttributeValue( eventChanges.approvedAttrs[k] ) );
                                validApproved.Add( details[i].Attributes[eventChanges.approvedAttrs[k]].Name );
                            }
                        }
                        for ( var k = 0; k < eventChanges.deniedAttrs.Count(); k++ )
                        {
                            if ( details[i].Attributes.ContainsKey( eventChanges.deniedAttrs[k] ) )
                            {
                                //Filter the list of denied changes to ones relevant to the support service before notifying the ministry
                                detailChanges.SetAttributeValue( eventChanges.deniedAttrs[k], details[i].GetAttributeValue( eventChanges.deniedAttrs[k] ) );
                                validDenied.Add( details[i].Attributes[eventChanges.deniedAttrs[k]].Name );
                            }
                        }
                        details[i].SaveAttributeValues();
                        //Update value to match so it doesn't show as a pending conflict anymore
                        detailChanges.SaveAttributeValues();
                    }
                }
                validApproved = validApproved.Distinct().ToList();
                validDenied = validDenied.Distinct().ToList();

                //Check for additional unresolved changes, if this action resolved everything then clean up the temporary change items and update the request status
                item.LoadAttributes();
                changes.LoadAttributes();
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
                    details.LoadAttributes();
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
                    //Clean up Pending Changes Items and Update Request Status to Confirmed
                    cci_svc.Delete( changes );
                    ccia_svc.Delete( changesAssoc );
                    foreach ( ContentChannelItem detail in details )
                    {
                        var detailChangesAssoc = detail.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventDetailsChangesContentChannelId );
                        var detailChanges = detailChangesAssoc.ChildContentChannelItem;
                        cci_svc.Delete( detailChanges );
                        ccia_svc.Delete( detailChangesAssoc );
                    }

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

                        var guids = GetAttributeValues( AttributeKeyBase.UserDashboardPage ).AsGuidOrNullList();
                        Page dashboard = new PageService( rockContext ).Get( guids.First().Value );

                        EventFormHelper.ConfirmedNotification( item, p, new PageReference( dashboard.Id ), GetAttributeValue( AttributeKeyBase.SharedWithAttrKey ), GetAttributeValue( AttributeKeyBase.SharingGroupType ).AsGuidOrNull() );
                    }
                    else
                    {
                        item.SetAttributeValue( "RequestStatus", "Pending Confirmation" );
                        item.SaveAttributeValue( "RequestStatus" );
                    }
                    rockContext.SaveChanges();
                }

                //Notifications
                ConcurrentBag<Task> taskBag = new ConcurrentBag<Task>();
                Task task = new Task( () =>
                {
                    PartialApprovalNotifications( item, validApproved, validDenied, events, notes );
                } );
                taskBag.Add( task );
                task.Start();

                return ActionOk( new { id = id } );
            }
            catch ( Exception ex )
            {
                ExceptionLogService.LogException( ex );
                return ActionBadRequest( ex.Message );
            }
        }

        /// <summary>
        /// Approve or Deny a service on a request
        /// </summary>
        /// <param name="id">The request</param>
        /// <param name="status">The status of their service request</param>
        /// <param name="section">The service</param>
        /// <returns></returns>
        [BlockAction]
        public BlockActionResult ChangeSectionStatus( string id, string statusKey, string value )
        {
            try
            {
                GetRequestResponse response = new GetRequestResponse();
                RockContext context = new RockContext();
                SetProperties();
                List<string> categories = EditCategories.Select( c => c.Name ).ToList();
                var editableStatuses = EventFormHelper.SectionMappings.Where( si => categories.Contains( si.category ) ).Select( si => si.status ).ToList();
                if ( !editableStatuses.Contains( statusKey ) )
                {
                    throw new UnauthorizedAccessException( "You are not able to make changes to that support service." );
                }
                var item = new ContentChannelItemService( context ).Get( id );
                item.LoadAttributes();
                item.SetAttributeValue( statusKey, value );
                item.SaveAttributeValue( statusKey );
                if ( item.GetAttributeValue( "RequestStatus" ) == "Pending Changes" )
                {
                    //Update on both original and changes so we don't end up with another unresolved change
                    var changesAssoc = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.ContentChannelId == EventChangesContentChannelId );
                    if ( changesAssoc != null )
                    {
                        var changes = changesAssoc.ChildContentChannelItem;
                        changes.LoadAttributes();
                        changes.SetAttributeValue( statusKey, value );
                        changes.SaveAttributeValue( statusKey );
                    }
                }
                var section = EventFormHelper.SectionMappings.FirstOrDefault( si => si.status == statusKey );
                string message = item.Title + " was updated";
                if ( section != null )
                {
                    message = section.section + " " + item.AttributeValues[statusKey].ValueFormatted + " for " + item.Title;
                }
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
                    //All Support Services Have Been Resolved
                    string requestStatus = item.GetAttributeValue( "RequestStatus" );
                    if ( requestStatus == "Pending Confirmation" )
                    {
                        item.SetAttributeValue( "RequestStatus", "Confirmed" );
                        item.SaveAttributeValue( "RequestStatus" );
                    }

                    var guids = GetAttributeValues( AttributeKeyBase.UserDashboardPage ).AsGuidOrNullList();
                    Page dashboard = new PageService( context ).Get( guids.First().Value );

                    EventFormHelper.ConfirmedNotification( item, GetCurrentPerson(), new PageReference( dashboard.Id ), GetAttributeValue( AttributeKeyBase.SharedWithAttrKey ), GetAttributeValue( AttributeKeyBase.SharingGroupType ).AsGuidOrNull() );
                }
                return ActionOk( message );
            }
            catch ( Exception ex )
            {
                return ActionBadRequest( ex.Message );
            }
        }

        /// <summary>
        /// Add a comment to a request
        /// </summary>
        /// <param name="id">The request</param>
        /// <param name="message">The comment to add</param>
        /// <param name="tags">Parties to notify</param>
        /// <returns></returns>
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
                    CommentNotifications( comment, request, tags );
                } );
                taskBag.Add( task );
                task.Start();

                var bag = PluginHelper.GetCommonContentChannelItemEntityBag( comment );
                return ActionOk( new { createdBy = p.FullName, comment = bag } );

            }
            catch ( Exception ex )
            {
                ExceptionLogService.LogException( ex );
                return ActionBadRequest( ex.Message );
            }
        }
        #endregion

        #region Helpers
        /// <summary>
        /// Load Events in the desired filters
        /// </summary>
        /// <param name="categories">Used to limit requests just to ones with a specific service being requested</param>
        /// <param name="statuses">Used to limit requests based on their overall status (i.e. no Drafts/Submitted)</param>
        /// <param name="lowerBound">The lower date bound for an event happening within this range</param>
        /// <param name="upperBound">The u[[er date bound for an event happening within this tange</param>
        /// <returns></returns>
        protected List<ContentChannelItemBag> LoadRequests( List<string> categories, List<string> statuses = null, SSPDashboardOption option = SSPDashboardOption.All, DateRangeParts eventDateRange = null, DateRangeParts eventModifiedRange = null, List<string> resources = null, string submitter = null, string ministry = null, string title = null )
        {
            SetProperties();

            // Limit requests only to ones that are requesting the service of relevance to the provider
            if ( categories == null || categories.Count == 0 )
            {
                categories = EditCategories.Select( c => c.Name ).ToList();
            }
            else
            {
                //Make sure they aren't requesting a category not relevant to them
                categories = categories.Where( c => EditCategories.Select( cat => cat.Name ).Contains( c ) ).ToList();
            }
            var map = EventFormHelper.SectionMappings.Where( sm => categories.Contains( sm.category ) && sm.attr != null ).ToList();
            var serviceAttrKeys = map.Select( sm => sm.attr ).ToList();
            var serviceStatusAttrKeys = map.Select( sm => sm.status ).ToList();

            if ( statuses == null || statuses.Count == 0 )
            {
                statuses = new List<string>() { "Pending Confirmation", "Confirmed", "In Progress", "Pending Changes", "Proposed Changes Denied", "Changes Accepted by User", "Cancelled by User" };
            }

            RockContext context = new RockContext();
            AttributeValueService av_svc = new AttributeValueService( context );
            var p = GetCurrentPerson();

            IEnumerable<ContentChannelItem> items = null;
            items = new ContentChannelItemService( context ).Queryable().Where( cci => cci.ContentChannelId == EventContentChannelId );
            ContentChannelItem item = items.First();
            item.LoadAttributes();
            AttributeCache eventDatesAttr = item.Attributes.FirstOrDefault( attr => attr.Key == "EventDates" ).Value;
            AttributeCache requestStatusAttr = item.Attributes.FirstOrDefault( attr => attr.Key == "RequestStatus" ).Value;
            AttributeCache requestTypeAttr = item.Attributes.FirstOrDefault( attr => attr.Key == "RequestType" ).Value;
            List<AttributeCache> serviceAttrs = item.Attributes.Where( attr => serviceAttrKeys.Contains( attr.Key ) ).Select( kvp => kvp.Value ).ToList();
            List<AttributeCache> serviceStatusAttrs = item.Attributes.Where( attr => serviceStatusAttrKeys.Contains( attr.Key ) ).Select( kvp => kvp.Value ).ToList();
            List<int> serviceAttrIds = serviceAttrs.Select( ac => ac.Id ).ToList();
            List<int> serviceStatusAttrIds = serviceStatusAttrs.Select( ac => ac.Id ).ToList();

            //If there is a modified on filter for events, filter on that first
            if ( eventModifiedRange != null && ( !String.IsNullOrEmpty( eventModifiedRange.lowerValue ) || !String.IsNullOrEmpty( eventModifiedRange.upperValue ) ) )
            {
                DateTime? lowerValue = null;
                DateTime? upperValue = null;
                if ( !String.IsNullOrEmpty( eventModifiedRange.lowerValue ) )
                {
                    lowerValue = DateTime.Parse( eventModifiedRange.lowerValue ).StartOfDay();
                }
                if ( !String.IsNullOrEmpty( eventModifiedRange.upperValue ) )
                {
                    upperValue = DateTime.Parse( eventModifiedRange.upperValue ).EndOfDay();
                }
                if ( lowerValue.HasValue && upperValue.HasValue )
                {
                    items = items.Where( i => i.ModifiedDateTime >= lowerValue.Value && i.ModifiedDateTime <= upperValue.Value );
                }
                else
                {
                    if ( lowerValue.HasValue )
                    {
                        items = items.Where( i => i.ModifiedDateTime >= lowerValue.Value );
                    }
                    if ( upperValue.HasValue )
                    {
                        items = items.Where( i => i.ModifiedDateTime <= upperValue.Value );
                    }
                }
            }

            //Only include requests that have been vetted by Event Request Admin
            items = FilterByStringMatch( context, items, requestStatusAttr, statuses );

            //Only include requests that are asking for a service of this SSP
            var requestedServices = av_svc.Queryable().Where( av => serviceAttrIds.Contains( av.AttributeId ) && av.ValueAsBoolean == true ).Select( av => av.EntityId ).Distinct();
            items = items.Join( requestedServices,
                    i => i.Id,
                    av => av,
                    ( i, av ) => i
                );

            if ( !String.IsNullOrEmpty( ministry ) )
            {
                //Only include requests for the ministry set in the filter
                items = FilterByStringMatch( context, items, ministryAttr, new List<string>() { ministry } );
            }

            if ( !String.IsNullOrEmpty( title ) )
            {
                //Only include requests matching the title set in the filter
                title = title.ToLower();
                items = items.Where( i => i.Title.ToLower().Contains( title ) );
            }

            //Only include items that match the desired status of the service
            if ( option == SSPDashboardOption.PendingConfirmation )
            {
                //This strategy will only pull up newly edited requests that have the specific attribute values
                //Doing the opposite pulls things from pending when not all of a SSPs services have been confirmed
                var services = av_svc.Queryable().Where( av => serviceAttrIds.Contains( av.AttributeId ) && av.Value == "True" ).GroupBy( av => av.EntityId );
                var completedProcessing = av_svc.Queryable().Where( av => serviceStatusAttrIds.Contains( av.AttributeId ) && av.Value != "0" )
                    .GroupBy( av => av.EntityId )
                    .Join( services,
                        status => status.Key,
                        service => service.Key,
                        ( status, service ) => new ServiceStatusFilterGrouping { key = status.Key, svc_ct = service.Count(), status_ct = status.Count() }
                    ).Where( grp => grp.svc_ct == grp.status_ct )
                    .Select( grp => grp.key );
                items = items.Where( i => !completedProcessing.Contains( i.Id ) );
            }
            else if ( option != SSPDashboardOption.All )
            {
                string sspStatusValue = option.ToString();
                var matchSSPStatus = av_svc.Queryable().Where( av => serviceStatusAttrIds.Contains( av.AttributeId ) && av.Value == sspStatusValue ).Select( av => av.EntityId ).Distinct();
                items = items.Where( i => matchSSPStatus.Contains( i.Id ) );
            }

            //Filter by resoureces requested for the event
            if ( resources != null && resources.Any() )
            {
                items = FilterByListIntersection( context, items, requestTypeAttr, resources );
            }

            if ( !String.IsNullOrEmpty( submitter ) )
            {
                //Only include requests matching the submitter set in the filter
                submitter = submitter.ToLower();
                items = items.Where( i => i.CreatedByPersonName.ToLower().Contains( submitter ) || i.ModifiedByPersonName.ToLower().Contains( submitter ) );
            }

            //Only include requests that match the event has date in range filter
            if ( eventDateRange != null && ( !String.IsNullOrEmpty( eventDateRange.lowerValue ) || !String.IsNullOrEmpty( eventDateRange.upperValue ) ) )
            {
                DateTime? lowerValue = null;
                DateTime? upperValue = null;
                if ( !String.IsNullOrEmpty( eventDateRange.lowerValue ) )
                {
                    lowerValue = DateTime.Parse( eventDateRange.lowerValue );
                }
                if ( !String.IsNullOrEmpty( eventDateRange.upperValue ) )
                {
                    upperValue = DateTime.Parse( eventDateRange.upperValue );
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
                    items = items.Join( eventDates,
                        i => i.Id,
                        av => av.EntityId,
                        ( i, av ) => i
                    );
                }
            }

            var events = items.Distinct().OrderByDescending( i => i.ModifiedDateTime ).Select( cci =>
            {
                var bag = PluginHelper.GetCommonContentChannelItemEntityBag( cci );
                bag.CreatedBy = cci.CreatedByPersonName;
                bag.ModifiedBy = cci.ModifiedByPersonName;
                bag.Id = cci.Id;

                //Only Load Attributes Visible to the Provider
                Rock.Attribute.Helper.LoadAttributes( cci, context, VisibleAttributes );
                bag.LoadAttributesAndValuesForPublicView( cci, RequestContext.CurrentPerson );
                return bag;
            } ).ToList();

            return events;
        }

        private IEnumerable<ContentChannelItem> FilterByStringMatch( RockContext context, IEnumerable<ContentChannelItem> items, AttributeCache attr, List<string> values )
        {
            AttributeValueService av_svc = new AttributeValueService( context );
            var matches = av_svc.Queryable().Where( av => av.AttributeId == attr.Id && values.Contains( av.Value ) );
            items = items.Join( matches,
                    i => i.Id,
                    av => av.EntityId,
                    ( i, av ) => i
                );

            return items;
        }

        private IEnumerable<ContentChannelItem> FilterByListIntersection( RockContext context, IEnumerable<ContentChannelItem> items, AttributeCache attr, List<string> values )
        {
            AttributeValueService av_svc = new AttributeValueService( context );
            var matches = av_svc.Queryable().Where( av => av.AttributeId == attr.Id ).ToList().Where( av =>
            {
                var list = av.Value.Split( ',' ).Select( v => v.Trim() ).ToList();
                var intersect = values.Intersect( list );
                if ( intersect.Count() > 0 )
                {
                    return true;
                }
                return false;
            } );
            items = items.Join( matches,
                    i => i.Id,
                    av => av.EntityId,
                    ( i, av ) => i
                );

            return items;
        }

        private IQueryable<ContentChannelItem> FilterByBoolean( RockContext context, IQueryable<ContentChannelItem> items, AttributeCache attr, bool value )
        {
            AttributeValueService av_svc = new AttributeValueService( context );
            var matches = av_svc.Queryable().Where( av => av.AttributeId == attr.Id && av.ValueAsBoolean == value );
            items = items.Join( matches,
                    i => i.Id,
                    av => av.EntityId,
                    ( i, av ) => i
                );

            return items;
        }

        /// <summary>
        /// Method to get the configuration values and set class level variables
        /// </summary>
        protected void SetProperties()
        {
            RockContext rockContext = new RockContext();
            ContentChannelService cc_svc = new ContentChannelService( rockContext );
            ContentChannelItemService cci_svc = new ContentChannelItemService( rockContext );
            Guid eventCCGuid = Guid.Empty;
            Guid eventDetailsCCGuid = Guid.Empty;
            Guid eventChangesCCGuid = Guid.Empty;
            Guid eventDetailsChangesCCGuid = Guid.Empty;
            Guid eventCommentsCCGuid = Guid.Empty;

            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.EventContentChannel ), out eventCCGuid ) )
            {
                ContentChannel cc = cc_svc.Get( eventCCGuid );
                EventContentChannelId = cc.Id;
                EventContentChannelTypeId = cc.ContentChannelTypeId;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.EventDetailsContentChannel ), out eventDetailsCCGuid ) )
            {
                ContentChannel dCC = cc_svc.Get( eventDetailsCCGuid );
                EventDetailsContentChannelId = dCC.Id;
                EventDetailsContentChannelTypeId = dCC.ContentChannelTypeId;

            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.EventChangesContentChannel ), out eventChangesCCGuid ) )
            {
                ContentChannel cc = cc_svc.Get( eventChangesCCGuid );
                EventChangesContentChannelId = cc.Id;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.EventDetailsChangesContentChannel ), out eventDetailsChangesCCGuid ) )
            {
                ContentChannel dCC = cc_svc.Get( eventDetailsChangesCCGuid );
                EventDetailsChangesContentChannelId = dCC.Id;
            }
            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.EventCommentsContentChannel ), out eventCommentsCCGuid ) )
            {
                ContentChannel cCC = cc_svc.Get( eventCommentsCCGuid );
                EventCommentsContentChannelId = cCC.Id;
            }

            List<Guid?> editCats = GetAttributeValues( AttributeKeyBase.EditCategories ).AsGuidOrNullList();
            if ( editCats.Any() )
            {
                EditCategories = new CategoryService( rockContext ).Queryable().Where( c => editCats.Contains( c.Guid ) ).ToList();
            }
            else
            {
                EditCategories = new List<Category>();
            }

            List<Guid?> viewCats = GetAttributeValues( AttributeKeyBase.ViewCategories ).AsGuidOrNullList();
            if ( viewCats.Any() )
            {
                ViewCategories = new CategoryService( rockContext ).Queryable().Where( c => viewCats.Contains( c.Guid ) ).ToList();
            }
            else
            {
                ViewCategories = new List<Category>();
            }

            VisibleAttributes = new List<AttributeCache>();
            EditableAttributes = new List<AttributeCache>();
            ContentChannelItem request = new ContentChannelItem() { ContentChannelId = EventContentChannelId, ContentChannelTypeId = EventContentChannelTypeId };
            request.LoadAttributes();
            ContentChannelItem detail = new ContentChannelItem() { ContentChannelId = EventDetailsContentChannelId, ContentChannelTypeId = EventDetailsContentChannelTypeId };
            detail.LoadAttributes();

            foreach ( Category c in EditCategories )
            {
                var attrsInCategory = request.Attributes.Select( kvp => kvp.Value ).Where( ac => ac.CategoryIds.Contains( c.Id ) );
                VisibleAttributes.AddRange( attrsInCategory );
                EditableAttributes.AddRange( attrsInCategory );
                attrsInCategory = detail.Attributes.Select( kvp => kvp.Value ).Where( ac => ac.CategoryIds.Contains( c.Id ) );
                VisibleAttributes.AddRange( attrsInCategory );
                EditableAttributes.AddRange( attrsInCategory );
            }
            foreach ( Category c in ViewCategories )
            {
                var attrsInCategory = request.Attributes.Select( kvp => kvp.Value ).Where( ac => ac.CategoryIds.Contains( c.Id ) );
                VisibleAttributes.AddRange( attrsInCategory );
                attrsInCategory = detail.Attributes.Select( kvp => kvp.Value ).Where( ac => ac.CategoryIds.Contains( c.Id ) );
                VisibleAttributes.AddRange( attrsInCategory );
            }

            ministryAttr = request.Attributes.FirstOrDefault( attr => attr.Key == "Ministry" ).Value;

            Guid sspsGuid = Guid.Empty;
            if ( Guid.TryParse( GetAttributeValue( AttributeKeyBase.SupportServicesList ), out sspsGuid ) )
            {
                DefinedType sspDT = new DefinedTypeService( rockContext ).Get( sspsGuid );
                SupportServices = new DefinedValueService( rockContext ).Queryable().Where( dv => dv.DefinedTypeId == sspDT.Id ).ToList();
                SupportServices.LoadAttributes();
            }

        }

        private ContentChannelItem FromViewModel( ContentChannelItemBag viewModel, bool forceContext = false, RockContext context = null )
        {
            Rock.Model.Person p = GetCurrentPerson();
            ContentChannelItem item = new ContentChannelItem()
            {
                ContentChannelId = viewModel.ContentChannelId,
                ContentChannelTypeId = viewModel.ContentChannelTypeId
            };
            if ( !String.IsNullOrEmpty( viewModel.IdKey ) )
            {
                if ( ( viewModel.AttributeValues.ContainsKey( "RequestStatus" ) && ( viewModel.AttributeValues["RequestStatus"] == "Submitted" || viewModel.AttributeValues["RequestStatus"] == "In Progress" || viewModel.AttributeValues["RequestStatus"] == "Draft" ) ) || forceContext )
                {
                    item = new ContentChannelItemService( context ).Get( viewModel.IdKey );
                }
                else
                {
                    item = new ContentChannelItemService( new RockContext() ).Get( viewModel.IdKey );
                }
            }
            item.LoadAttributes();
            item.Title = viewModel.Title;
            string dateKey = GetAttributeValue( "EventDate" );
            foreach ( KeyValuePair<string, string> av in viewModel.AttributeValues )
            {
                if ( av.Key == dateKey )
                {
                    item.SetAttributeValue( av.Key, av.Value );
                }
                else
                {
                    item.SetPublicAttributeValue( av.Key, av.Value, null, false );
                }
            }

            return item;
        }

        /// <summary>
        /// Method to verify the permissions the current person has for this request
        /// </summary>
        /// <param name="request">The Event Request Content Channel Item</param>
        /// <returns>Auth model with view and edit permissions for the current person</returns>
        private RequestAuthorization CheckRequestPermissions( ContentChannelItem request )
        {
            using ( RockContext context = new RockContext() )
            {
                var p = GetCurrentPerson();
                bool isEventAdmin = CheckSecurityRole( context, AttributeKeyBase.EventAdminRole );
                bool isRoomAdmin = CheckSecurityRole( context, AttributeKeyBase.RoomAdminRole );
                bool isSSP = CheckSecurityRole( context, AttributeKeyBase.ProviderRole );
                Guid? sharedRequestGroupTypeGuid = GetAttributeValue( AttributeKeyBase.SharingGroupType ).AsGuidOrNull();
                return EventFormHelper.CheckRequestPermissions( request, p, isEventAdmin, isRoomAdmin, isSSP, sharedRequestGroupTypeGuid, GetAttributeValue( AttributeKeyBase.SharedWithAttrKey ), GetAttributeValue( AttributeKeyBase.SupportServicesList ).AsGuidOrNull(), GetAttributeValue( AttributeKeyBase.ProviderRole ).AsGuidOrNull() );
            }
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

        /// <summary>
        /// Notify users of new comment
        /// </summary>
        /// <param name="comment">The comment that was added</param>
        /// <param name="item">The request</param>
        /// <param name="tags">Specific tags</param>
        private void CommentNotifications( ContentChannelItem comment, ContentChannelItem item, List<string> tags )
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

            //Add Recipients
            if ( tags.Contains( "Ministry" ) )
            {
                //Notify the ministry about the comment
                url = this.GetLinkedPageUrl( AttributeKeyBase.UserDashboardPage, queryParams );
                subject = p.FullName + " Has Added a Comment to " + item.Title;
                message = "<p>This comment has been added to your request, " + item.Title + "</p>" +
                    "<blockquote>" + comment.Content + "</blockquote><br/>" +
                    "<p style='width: 100%; text-align: center;'><a href = '" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style = 'background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;' > Open Request </a></p>" +
                    "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin and Support Service Providers.</i></p>";
                message = header + message + footer;

                List<Person> users = EventFormHelper.GetRequestUsers( item, GetAttributeValue( AttributeKeyBase.SharedWithAttrKey ), GetAttributeValue( AttributeKeyBase.SharingGroupType ).AsGuidOrNull() ).Where( u => u.Id != p.Id ).ToList();

                if ( users.Count() > 0 )
                {
                    EventFormHelper.SendNotification( subject, message, users );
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

                    List<Person> users = EventFormHelper.GetAdminUsers( roleDetails.GetAttributeValue( "SecurityRole" ).AsGuid().ToString() ).Where( u => u.Id != p.Id ).ToList();
                    users.Remove( p );

                    if ( users.Count() > 0 )
                    {
                        EventFormHelper.SendNotification( subject, message, users );
                    }
                }
            }
        }

        /// <summary>
        /// Notify users that changes to a support service have been resolved
        /// </summary>
        /// <param name="item">The request</param>
        /// <param name="message">Custom message from the SSP to the ministry</param>
        private void PartialApprovalNotifications( ContentChannelItem item, List<string> approved, List<string> denied, List<EventPartialApproval> events, string notes )
        {
            RockContext context = new RockContext();
            Person p = GetCurrentPerson();
            GlobalAttributesCache attributesCache = GlobalAttributesCache.Get();
            string url = "";
            Dictionary<string, string> queryParams = new Dictionary<string, string>();
            string baseUrl = attributesCache.GetValue( "InternalApplicationRoot" );

            var header = attributesCache.GetValue( "EmailHeader" );
            var footer = attributesCache.GetValue( "EmailFooter" );

            RockEmailMessage email = new RockEmailMessage();
            url = this.GetLinkedPageUrl( AttributeKeyBase.UserDashboardPage, queryParams );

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
                message += "<li>" + approved[i] + "</li>";
            }
            message += "</ul>";
            message += "<strong>Denied Modifications</strong><br/>";
            message += "<ul>";
            for ( int i = 0; i < denied.Count(); i++ )
            {
                message += "<li>" + denied[i] + "</li>";
            }
            message += "</ul>";

            if ( events.Count() > 1 )
            {
                for ( int i = 0; i < events.Count(); i++ )
                {
                    var e = item.ChildItems.FirstOrDefault( ci => ci.ChildContentChannelItem.IdKey == events[i].eventidKey );
                    if ( e != null )
                    {
                        message += "<strong>Approved Modifications for " + DateTime.Parse( e.GetAttributeValue( "EventDate" ) ).ToString( "MM/dd/yyyy" ) + "</strong><br/>";
                        message += "<ul>";
                        for ( int k = 0; i < events[i].approvedAttrs.Count(); k++ )
                        {
                            string attrName = e.ChildContentChannelItem.Attributes[events[i].approvedAttrs[k]].Name;
                            if ( approved.Contains( attrName ) )
                            {
                                message += "<li>" + attrName + "</li>";
                            }
                        }
                        message += "</ul>";
                        message += "<strong>Denied Modifications for " + DateTime.Parse( e.GetAttributeValue( "EventDate" ) ).ToString( "MM/dd/yyyy" ) + "</strong><br/>";
                        message += "<ul>";
                        for ( int k = 0; i < events[i].deniedAttrs.Count(); k++ )
                        {
                            string attrName = e.ChildContentChannelItem.Attributes[events[i].deniedAttrs[k]].Name;
                            if ( denied.Contains( attrName ) )
                            {
                                message += "<li>" + attrName + "</li>";
                            }
                        }
                        message += "</ul>";
                    }
                }
            }

            message = "<p style='width: 100%; text-align: center;'><a href = '" + baseUrl + url.Substring( 1 ) + "?Id=" + item.Id + "' style = 'background-color: rgb(5,69,87); color: #fff; font-weight: bold; font-size: 16px; padding: 15px;' > Open Request </a></p>" +
                "<p style='color: #347689; text-align: center; margin-top: 12px;'><i>Replies to this email will not be received. Open your event request to communicate with the Event Admin and Support Service Providers.</i></p>";
            message = header + message + footer;

            List<Person> users = EventFormHelper.GetRequestUsers( item, GetAttributeValue( AttributeKeyBase.SharedWithAttrKey ), GetAttributeValue( AttributeKeyBase.SharingGroupType ).AsGuidOrNull() ).Where( u => u.Id != p.Id ).ToList();

            if ( users.Count() > 0 )
            {
                EventFormHelper.SendNotification( subject, message, users );
            }

        }

        #endregion

        #region Classes
        public partial class ProviderViewModel
        {
            public List<ContentChannelItemBag> events { get; set; }
            public List<ContentChannelItemBag> pending { get; set; }
            public List<ContentChannelItemBag> cancelled { get; set; }
            public AttributeCache ministryAttr { get; set; }
            public List<DefinedValue> locations { get; set; }
            public List<DefinedValue> ministries { get; set; }
            public List<DefinedValue> budgetLines { get; set; }
            public List<AttributeMatrix> locationSetupMatrix { get; set; }
            public List<AttributeMatrixItem> locationSetupMatrixItem { get; set; }
            public List<Category> editCategories { get; set; }
            public List<Category> viewCategories { get; set; }
        }

        protected enum SSPDashboardOption
        {
            PendingConfirmation = 0,
            Confirmed = 1,
            Denied = 2,
            Cancelled = 3,
            All = 4
        }

        public class GetRequestResponse
        {
            public ContentChannelItemBag request { get; set; }
            public ContentChannelItemBag requestChanges { get; set; }
            public List<Comment> comments { get; set; }
            public List<Details> details { get; set; }
            public PersonBag createdBy { get; set; }
            public PersonBag modifiedBy { get; set; }
        }

        public class Details
        {
            public ContentChannelItemBag detail { get; set; }
            public ContentChannelItemBag detailChanges { get; set; }
        }

        private class ServiceStatusFilterGrouping
        {
            public int? key { get; set; }
            public int svc_ct { get; set; }
            public int status_ct { get; set; }
        }
        #endregion
    }
}
