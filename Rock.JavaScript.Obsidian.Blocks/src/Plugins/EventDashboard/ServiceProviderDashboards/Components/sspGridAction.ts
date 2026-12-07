import { defineComponent, PropType } from "vue";
import { ContentChannelItemBag } from "../../../ViewModels/contentChannelItemBag"
import { Badge } from "ant-design-vue"
import RockButton from "@Obsidian/Controls/rockButton.obs"
import PopOver from "@Obsidian/Controls/popOver.obs"
import helper from "../../Helpers/helper"


export default defineComponent({
  name: "EventDashboard.Components.SSP.GridAction",
  components: {
    "a-badge": Badge,
    "rck-pop": PopOver,
    "rck-btn": RockButton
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
      if(this.request?.attributes && this.request?.attributeValues && this.editCategories?.length > 0) {
        this.editCategories?.forEach(cat => {
          let info = this.helper.sectionInfo.filter(si => {
            return cat == si.cat
          })[0]
          if(!this.categoriesWithChanges.includes(cat)) {
            //Verify that the action does not have any pending changes that need to be resolved 
            //before the SSP can take action on the status of the support service
            let statusKey = info.status
            let statusAttr = this.request?.attributes[statusKey] as any
            let serviceKey = info.attr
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
    <div class="d-flex">
      <rck-btn class="mr-1 btn-circle" btnType="yellow" v-if="request.attributeValues.RequestStatus != 'In Progress'" @click="updateStatus(request.idKey, 'In Progress')">
        <i class="fas fa-tasks"></i>
      </rck-btn>
      <rck-btn class="mr-1 btn-circle" btnType="accent" v-if="request.attributeValues.RequestStatus != 'Approved'" @click="updateStatus(request.idKey, 'Approved')">
        <i class="fas fa-check-circle"></i>
      </rck-btn>
    </div>
    <template #activator="props">
      <rck-btn :btnType="btnColor" @click="visible = !visible">{{request.attributeValues.RequestStatus}}</rck-btn>
    </template>
  </rck-pop>
</a-badge>
`
});
