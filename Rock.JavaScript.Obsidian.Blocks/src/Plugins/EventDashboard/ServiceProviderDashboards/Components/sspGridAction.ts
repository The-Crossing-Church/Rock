import { defineComponent, PropType } from "vue";
import { ContentChannelItemBag } from "../../../ViewModels/contentChannelItemBag"
import { Badge } from "ant-design-vue"
import RockButton from "@Obsidian/Controls/rockButton.obs"
import PopOver from "@Obsidian/Controls/popOver.obs"
import SupportServiceButton from "./supportServiceButton"
import helper from "../../Helpers/helper"


export default defineComponent({
  name: "EventDashboard.Components.SSP.GridAction",
  components: {
    "a-badge": Badge,
    "rck-pop": PopOver,
    "rck-btn": RockButton,
    "tcc-ssp-btn": SupportServiceButton
  },
  props: {
    request: Object as PropType<ContentChannelItemBag>,
    editCategories: Array<String>
  },
  setup() {

  },
  data() {
    return {
      helper: helper,
      visible: false,
      isFilter: false
    };
  },
  computed: {
    btnColor() {
      return this.request?.attributeValues?.RequestStatus?.replace(" ", "").replace(" ", "").toLowerCase().replace("legacyrequest", "default")
    },
    sspActions() {
      let sspActions = [] as any[]
      let categoriesWithChanges = []
      if(this.request?.attributes && this.request?.attributeValues && this.editCategories?.length > 0) {
        if(this.request?.attributeValues.RequestStatus == "Pending Changes") {
          //Method to determine what sections have pending changes and if the SSP needs to   
          //resolve those before taking action on the status of their support service 
          let request = this.request as any
          let updatedAttributeCategories = [] as any
          if(request?.attributeValues && request?.changes?.attributeValues) {
            Object.keys(request.attributeValues).forEach(key => {
              if(request.attributeValues[key] != request.changes.attributeValues[key]) {
                if(request.attributes[key] && request.attributes[key].categories?.length > 0) {
                  updatedAttributeCategories.push(...request.attributes[key]?.categories?.map(c => c.name))
                }
              }
            })
            request.childItems.forEach(detail => {
              Object.keys(detail.attributeValues).forEach(key => {
                if(detail.attributeValues[key] != detail.changes.attributeValues[key]) {
                  if(detail.attributes[key] && detail.attributes[key].categories?.length > 0) {
                    updatedAttributeCategories.push(...detail.attributes[key].categories.map(c => c.name))
                  }
                }
              })
            })
          }
          categoriesWithChanges = updatedAttributeCategories.filter((cat, idx, list) => {
            if(cat && list.indexOf(cat) == idx) {
              return this.editCategories.includes(cat)
            }
            return false
          })
        }
        this.editCategories?.forEach(cat => {
          let info = this.helper.sectionInfo.filter(si => {
            return cat == si.cat
          })[0]
          if(!categoriesWithChanges.includes(cat) && this.request?.attributes && this.request?.attributeValues) {
            //Verify that the action does not have any pending changes that need to be resolved 
            //before the SSP can take action on the status of the support service
            let statusKey = info.status 
            let serviceKey = info.attr 
            if(serviceKey && statusKey) {
              let statusAttr = this.request?.attributes[statusKey] as any
              let service = this.request?.attributeValues[serviceKey]
              if(statusAttr && service == 'True') {
                let options = JSON.parse(statusAttr.configurationValues.values)
                let status = this.request?.attributeValues[statusKey]
                let currentStatus = options.filter(opt => opt.value == status)
                if(currentStatus && currentStatus.length > 0) {
                  currentStatus = currentStatus[0]
                } else {
                  currentStatus = options[0]
                }
                options.filter(opt => opt.value != status).forEach(opt => {
                  sspActions.push({ service: info.section, action: opt.text, value: opt.value, statusKey: statusKey })
                })
              }
            }
          }
        })
      }
      return sspActions
    },
  },
  methods: {
    updateStatus(id: string, status: string) {
      this.$emit("updatestatus", id, status)
    },
    addBuffer(id: string) {
      this.$emit("addbuffer", id)
      this.visible = false
    },
    updateSupportService(statusKey: string, value: string){
      this.$emit('updateSupportService', statusKey, value, this.request?.idKey)
    }
  },
  watch: {
    
  },
  mounted() {
    //Want to use the pick existing value filter for the grid 
    //don't want the options to be working buttons though 
    //hopefully there will be an option or custom filter in the future
    //that can provide a different value for the filter popover
    this.isFilter = JSON.stringify(this.$parent.$refs) == "{}"
  },
  template: `
<div v-if="isFilter">
  {{request.attributeValues.RequestStatus}}
</div>
<a-badge v-else :count="request.attributeValues.CommentNotifications">
  <rck-pop v-model:isVisible="visible" trigger="click" placement="top">
    <tcc-ssp-btn
      v-for="action in sspActions"
      :service="action.service"
      :action="action.action"
      :value="action.value"
      :statusKey="action.statusKey"
      className="mb-2"
      emits="updateSupportService"
      v-on:updateSupportService="updateSupportService"
    ></tcc-ssp-btn>
    <template #activator="props">
      <rck-btn :btnType="btnColor" @click="visible = !visible">{{request.attributeValues.RequestStatus}}</rck-btn>
    </template>
  </rck-pop>
</a-badge>
`
});
